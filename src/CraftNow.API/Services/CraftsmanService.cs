using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class CraftsmanService : ICraftsmanService
{
    private readonly ApplicationDbContext _db;

    public CraftsmanService(ApplicationDbContext db) => _db = db;

    public async Task<PaginatedResponse<CraftsmanProfileDto>> GetCraftsmenAsync(
        TradeType? trade = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Craftsman && u.IsVerified);

        if (trade.HasValue)
        {
            var tradeInt = (int)trade.Value;
            query = query.Where(u => u.TradeIds.Contains(tradeInt));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.FirstName, pattern) ||
                EF.Functions.ILike(u.LastName, pattern));
        }

        var totalCount = await query.CountAsync(ct);

        // M7: split the old single-query-with-correlated-subselects into two
        // round-trips. Before: 1 page query + 2 subqueries per user (→ ~41
        // round-trips for pageSize=20 on some providers/plans). After: one
        // page query + one GROUP BY on Reviews for the page's ids. Same two
        // round-trips regardless of page size.
        var raw = await query
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new CraftsmanProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                PhoneNumber = u.PhoneNumber,
                City = u.City,
                TradeIds = u.TradeIds,
                Bio = u.Bio,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                IsAvailable = u.IsAvailable,
                AvailabilityNote = u.AvailabilityNote,
                // AverageRating + ReviewCount intentionally zero here; merged
                // in from the single aggregate query below.
                AverageRating = 0,
                ReviewCount = 0,
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
                MapPresenceMode = u.MapPresenceMode,
                HourlyRate = u.HourlyRate,
                ExperienceYears = u.ExperienceYears,
                Skills = u.Skills,
            })
            .ToListAsync(ct);

        await AttachReviewAggregatesAsync(raw, ct);

        var items = raw.Select(MapToDto).ToList();

        return new PaginatedResponse<CraftsmanProfileDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// M7: single GROUP BY query to decorate a batch of craftsman projections
    /// with AverageRating + ReviewCount. Call with any IEnumerable of projections;
    /// mutates in place. No-op if the input is empty.
    /// </summary>
    private async Task AttachReviewAggregatesAsync(
        IEnumerable<CraftsmanProjection> projections,
        CancellationToken ct = default)
    {
        var byId = projections.ToDictionary(p => p.Id);
        if (byId.Count == 0) return;

        var ids = byId.Keys.ToList();

        // Grouped by (craftsman, rating) rather than craftsman alone. Still one round
        // trip, but it also yields the 1-5 star histogram — which the profile page used
        // to compute client-side by counting the full review array. Now that reviews are
        // paginated the client only ever sees one page, so the breakdown has to come
        // from here. Average and total are derived from the same rows.
        var buckets = await _db.Reviews
            .AsNoTracking()
            .Where(r => ids.Contains(r.CraftsmanId))
            .GroupBy(r => new { r.CraftsmanId, r.Rating })
            .Select(g => new { g.Key.CraftsmanId, g.Key.Rating, Count = g.Count() })
            .ToListAsync(ct);

        foreach (var group in buckets.GroupBy(b => b.CraftsmanId))
        {
            if (!byId.TryGetValue(group.Key, out var proj)) continue;

            var breakdown = new int[5];
            var total = 0;
            var weighted = 0L;

            foreach (var bucket in group)
            {
                // Ratings are constrained to 1-5 at the DTO, but a bad row must not
                // index out of bounds and take down a public profile page.
                if (bucket.Rating is < 1 or > 5) continue;
                breakdown[bucket.Rating - 1] = bucket.Count;
                total += bucket.Count;
                weighted += (long)bucket.Rating * bucket.Count;
            }

            proj.ReviewCount = total;
            proj.AverageRating = total == 0 ? 0 : (double)weighted / total;
            proj.RatingBreakdown = breakdown;
        }
    }

    public async Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id, CancellationToken ct = default)
    {
        var raw = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.Role == UserRole.Craftsman && u.IsVerified)
            .Select(u => new CraftsmanProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                PhoneNumber = u.PhoneNumber,
                City = u.City,
                TradeIds = u.TradeIds,
                Bio = u.Bio,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                IsAvailable = u.IsAvailable,
                AvailabilityNote = u.AvailabilityNote,
                AverageRating = 0, // filled in by AttachReviewAggregatesAsync
                ReviewCount = 0,
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
                MapPresenceMode = u.MapPresenceMode,
                HourlyRate = u.HourlyRate,
                ExperienceYears = u.ExperienceYears,
                Skills = u.Skills,
            })
            .FirstOrDefaultAsync(ct);

        if (raw is null) return null;
        await AttachReviewAggregatesAsync(new[] { raw }, ct);
        return MapToDto(raw);
    }

    public async Task<List<CraftsmanMapPinDto>> GetMapPinsAsync(
        TradeType? trade = null,
        bool verifiedOnly = false,
        bool availableOnly = false,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // Composite visibility predicate. Static craftsmen need a ServiceLat coord
        // and are always shown; Live craftsmen need a CurrentLat coord AND an
        // unexpired TTL. Off craftsmen and any row missing the needed coord drop out.
        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Craftsman)
            .Where(u => !u.IsBanned && !u.IsDeleted && u.IsVerified)
            .Where(u =>
                (u.MapPresenceMode == MapPresenceMode.Static && u.ServiceLatitude != null && u.ServiceLongitude != null)
                ||
                (u.MapPresenceMode == MapPresenceMode.Live
                    && u.CurrentLatitude != null && u.CurrentLongitude != null
                    && u.OnlineUntil != null && u.OnlineUntil > now));

        if (trade.HasValue)
        {
            var tradeInt = (int)trade.Value;
            query = query.Where(u => u.TradeIds.Contains(tradeInt));
        }

        // IsVerified is now always enforced in the base query above.
        if (availableOnly) query = query.Where(u => u.IsAvailable);

        // M7: same two-query pattern as GetCraftsmenAsync — fetch pin data first,
        // then batch GROUP BY on Reviews for all IDs. Before: 2 correlated
        // subqueries per craftsman row. After: one flat query + one aggregate.
        var raw = await query
            .Select(u => new MapPinProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                TradeIds = u.TradeIds,
                AverageRating = 0,
                ReviewCount = 0,
                IsVerified = u.IsVerified,
                IsAvailable = u.IsAvailable,
                PresenceMode = u.MapPresenceMode,
                ServiceLatitude = u.ServiceLatitude,
                ServiceLongitude = u.ServiceLongitude,
                CurrentLatitude = u.CurrentLatitude,
                CurrentLongitude = u.CurrentLongitude,
            })
            .ToListAsync(ct);

        // Batch review aggregates in a single GROUP BY query.
        if (raw.Count > 0)
        {
            var ids = raw.Select(p => p.Id).ToList();
            var byId = raw.ToDictionary(p => p.Id);
            var aggregates = await _db.Reviews
                .AsNoTracking()
                .Where(r => ids.Contains(r.CraftsmanId))
                .GroupBy(r => r.CraftsmanId)
                .Select(g => new { CraftsmanId = g.Key, Avg = g.Average(r => (double)r.Rating), Count = g.Count() })
                .ToListAsync(ct);

            foreach (var a in aggregates)
            {
                if (byId.TryGetValue(a.CraftsmanId, out var pin))
                {
                    pin.AverageRating = a.Avg;
                    pin.ReviewCount = a.Count;
                }
            }
        }

        return raw.Select(p =>
        {
            // Safe to assume non-null because the SQL WHERE already filtered out
            // anyone with a null coord in the relevant column for their mode.
            var (lat, lng) = p.PresenceMode == MapPresenceMode.Live
                ? (p.CurrentLatitude!.Value, p.CurrentLongitude!.Value)
                : (p.ServiceLatitude!.Value, p.ServiceLongitude!.Value);

            var (jLat, jLng) = MapCoordJitter.Round(lat, lng);

            return new CraftsmanMapPinDto
            {
                Id = p.Id,
                FullName = p.FirstName + " " + p.LastName,
                ProfilePhotoUrl = p.ProfilePhotoUrl,
                Trades = p.TradeIds.Select(i => (TradeType)i).ToList(),
                AverageRating = p.AverageRating,
                ReviewCount = p.ReviewCount,
                IsVerified = p.IsVerified,
                IsAvailable = p.IsAvailable,
                Latitude = jLat,
                Longitude = jLng,
                PinType = p.PresenceMode == MapPresenceMode.Live ? "live" : "static",
            };
        }).ToList();
    }

    public async Task<ICraftsmanService.PresenceUpdateResult> UpdatePresenceAsync(
        Guid craftsmanId,
        double latitude,
        double longitude,
        CancellationToken ct = default)
    {
        // M6: read-modify-write with EF's per-SaveChanges transaction. Two
        // heartbeats racing within the same ~100ms window can still have one
        // coord-update overwritten by the other — but the impact is minor
        // (the later OnlineUntil always wins inside the same write) and a
        // switch to ExecuteUpdateAsync would break the suite's InMemory
        // DbContext (relational-only API). If presence races become a real
        // concern, add `[ConcurrencyCheck]` on OnlineUntil and catch the
        // exception — still compatible with SaveChanges + InMemory.
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == craftsmanId, ct);
        if (user is null) return ICraftsmanService.PresenceUpdateResult.NotFound;
        if (user.MapPresenceMode != MapPresenceMode.Live)
            return ICraftsmanService.PresenceUpdateResult.NotLiveMode;

        user.CurrentLatitude = latitude;
        user.CurrentLongitude = longitude;
        user.OnlineUntil = DateTime.UtcNow.AddMinutes(15);
        await _db.SaveChangesAsync(ct);
        return ICraftsmanService.PresenceUpdateResult.Success;
    }

    public async Task<ICraftsmanService.PresenceUpdateResult> GoOfflineAsync(
        Guid craftsmanId,
        CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == craftsmanId, ct);
        if (user is null) return ICraftsmanService.PresenceUpdateResult.NotFound;

        // Leave CurrentLat/Lng — they're not sensitive once OnlineUntil has passed.
        // Clearing only OnlineUntil keeps the code narrow and makes "re-go-online"
        // cheap (no need to re-set coord until the next heartbeat).
        user.OnlineUntil = null;
        await _db.SaveChangesAsync(ct);
        return ICraftsmanService.PresenceUpdateResult.Success;
    }

    private static CraftsmanProfileDto MapToDto(CraftsmanProjection p) => new()
    {
        Id = p.Id,
        FullName = p.FirstName + " " + p.LastName,
        // Anti-bypass: craftsman contact is never exposed through the public/client
        // browse. It is revealed only post-deal, via the accepted bid on the job.
        PhoneNumber = string.Empty,
        WhatsAppLink = string.Empty,
        City = p.City,
        Trades = p.TradeIds.Select(i => (TradeType)i).ToList(),
        Bio = p.Bio,
        ProfilePhotoUrl = p.ProfilePhotoUrl,
        IsAvailable = p.IsAvailable,
        AvailabilityNote = p.AvailabilityNote,
        AverageRating = p.AverageRating,
        ReviewCount = p.ReviewCount,
        RatingBreakdown = p.RatingBreakdown,
        PortfolioUrls = p.PortfolioUrls,
        IsVerified = p.IsVerified,
        AvailabilitySchedule = p.AvailabilitySchedule,
        MapPresenceMode = p.MapPresenceMode.ToString(),
        HourlyRate = p.HourlyRate,
        ExperienceYears = p.ExperienceYears,
        Skills = p.Skills,
    };

    private sealed class CraftsmanProjection
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string City { get; set; } = string.Empty;
        public List<int> TradeIds { get; set; } = [];
        public string? Bio { get; set; }
        public string? ProfilePhotoUrl { get; set; }
        public bool IsAvailable { get; set; }
        public string? AvailabilityNote { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        /// <summary>Counts per star, index 0 = 1★ .. index 4 = 5★.</summary>
        public int[] RatingBreakdown { get; set; } = new int[5];
        public List<string> PortfolioUrls { get; set; } = [];
        public bool IsVerified { get; set; }
        public string? AvailabilitySchedule { get; set; }
        public MapPresenceMode MapPresenceMode { get; set; }
        public decimal? HourlyRate { get; set; }
        public int? ExperienceYears { get; set; }
        public List<string> Skills { get; set; } = [];
    }

    private sealed class MapPinProjection
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }
        public List<int> TradeIds { get; set; } = [];
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public bool IsVerified { get; set; }
        public bool IsAvailable { get; set; }
        public MapPresenceMode PresenceMode { get; set; }
        public double? ServiceLatitude { get; set; }
        public double? ServiceLongitude { get; set; }
        public double? CurrentLatitude { get; set; }
        public double? CurrentLongitude { get; set; }
    }
}
