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
        int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Craftsman);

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

        var totalCount = await query.CountAsync();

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
                AverageRating = _db.Reviews
                    .Where(r => r.CraftsmanId == u.Id)
                    .Select(r => (double?)r.Rating)
                    .Average() ?? 0,
                ReviewCount = _db.Reviews.Count(r => r.CraftsmanId == u.Id),
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
                MapPresenceMode = u.MapPresenceMode,
                HourlyRate = u.HourlyRate,
            })
            .ToListAsync();

        var items = raw.Select(MapToDto).ToList();

        return new PaginatedResponse<CraftsmanProfileDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id)
    {
        var raw = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.Role == UserRole.Craftsman)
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
                AverageRating = _db.Reviews
                    .Where(r => r.CraftsmanId == u.Id)
                    .Select(r => (double?)r.Rating)
                    .Average() ?? 0,
                ReviewCount = _db.Reviews.Count(r => r.CraftsmanId == u.Id),
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
                MapPresenceMode = u.MapPresenceMode,
                HourlyRate = u.HourlyRate,
            })
            .FirstOrDefaultAsync();

        return raw is null ? null : MapToDto(raw);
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
            .Where(u => !u.IsBanned && !u.IsDeleted)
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

        if (verifiedOnly) query = query.Where(u => u.IsVerified);
        if (availableOnly) query = query.Where(u => u.IsAvailable);

        // Project to a minimal shape. Rating + review count are subqueries to
        // avoid pulling the whole Reviews table per user. Coord fields are both
        // candidates flattened here; jitter + pin-type selection happens in-memory
        // after the query returns so we don't bloat the SQL.
        var raw = await query
            .Select(u => new MapPinProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                TradeIds = u.TradeIds,
                AverageRating = _db.Reviews
                    .Where(r => r.CraftsmanId == u.Id)
                    .Select(r => (double?)r.Rating)
                    .Average() ?? 0,
                ReviewCount = _db.Reviews.Count(r => r.CraftsmanId == u.Id),
                IsVerified = u.IsVerified,
                IsAvailable = u.IsAvailable,
                PresenceMode = u.MapPresenceMode,
                ServiceLatitude = u.ServiceLatitude,
                ServiceLongitude = u.ServiceLongitude,
                CurrentLatitude = u.CurrentLatitude,
                CurrentLongitude = u.CurrentLongitude,
            })
            .ToListAsync(ct);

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
        PhoneNumber = p.PhoneNumber ?? "",
        WhatsAppLink = p.PhoneNumber != null
            ? "https://wa.me/" + p.PhoneNumber.Replace("+", "").Replace(" ", "")
            : string.Empty,
        City = p.City,
        Trades = p.TradeIds.Select(i => (TradeType)i).ToList(),
        Bio = p.Bio,
        ProfilePhotoUrl = p.ProfilePhotoUrl,
        IsAvailable = p.IsAvailable,
        AvailabilityNote = p.AvailabilityNote,
        AverageRating = p.AverageRating,
        ReviewCount = p.ReviewCount,
        PortfolioUrls = p.PortfolioUrls,
        IsVerified = p.IsVerified,
        AvailabilitySchedule = p.AvailabilitySchedule,
        MapPresenceMode = p.MapPresenceMode.ToString(),
        HourlyRate = p.HourlyRate,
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
        public List<string> PortfolioUrls { get; set; } = [];
        public bool IsVerified { get; set; }
        public string? AvailabilitySchedule { get; set; }
        public MapPresenceMode MapPresenceMode { get; set; }
        public decimal? HourlyRate { get; set; }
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
