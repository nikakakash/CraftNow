using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure;
using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class JobRequestService : IJobRequestService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;
    private readonly IGeocoder _geocoder;
    private readonly ICreditService _creditService;

    public JobRequestService(ApplicationDbContext db, INotificationService notifications, IGeocoder geocoder, ICreditService creditService)
    {
        _db = db;
        _notifications = notifications;
        _geocoder = geocoder;
        _creditService = creditService;
    }

    public async Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request, CancellationToken ct = default)
    {
        var jobRequest = new JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            TradeType = request.TradeType,
            Description = request.Description,
            SubCategory = request.SubCategory,
            Budget = request.Budget,
            // M13: normalize to UTC instant; see CreateBookingRequest for rationale.
            PreferredDate = request.PreferredDate?.UtcDateTime,
            Address = request.Address,
            Urgency = request.Urgency,
            ContactPhone = request.ContactPhone,
            ImageUrls = request.ImageUrls
        };

        // Best-effort geocode. The request's address is free-text — a failed
        // geocode just means no distance badge on this job, not a rejected post.
        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            var coords = await _geocoder.GeocodeAsync(request.Address + ", Tbilisi, Georgia");
            if (coords is { } c)
            {
                jobRequest.Latitude = c.Latitude;
                jobRequest.Longitude = c.Longitude;
            }
        }

        _db.JobRequests.Add(jobRequest);
        await _db.SaveChangesAsync(ct);

        // Job owner always sees full details.
        return await GetJobRequestByIdAsync(jobRequest.Id, viewerId: customerId, ct: ct)
               ?? throw new InvalidOperationException("Failed to create job request.");
    }

    public async Task<PaginatedResponse<JobRequestDto>> GetOpenJobRequestsAsync(
        TradeType? trade = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        double? viewerLat = null,
        double? viewerLng = null,
        Guid? viewerId = null,
        bool viewerIsAdmin = false,
        CancellationToken ct = default)
    {
        // D2: clamp before the query. Endpoint is anonymous, so without this
        // `?pageSize=99999999` would force EF to materialize tens of millions
        // of rows across .Include(Customer) + .Include(Bids).ThenInclude(Craftsman),
        // each with their joins expanded — trivial memory DoS. Sibling services
        // (CraftsmanService, AdminService) already clamp identically.
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.JobRequests
            .Include(j => j.Customer)
            .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
            .Where(j => j.Status == JobRequestStatus.Open);

        if (trade.HasValue)
            query = query.Where(j => j.TradeType == trade.Value);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(j => j.Description.Contains(search));

        var totalCount = await query.CountAsync(ct);

        var jobs = await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var ratings = await FetchBidCraftsmanRatingsAsync(jobs, ct);

        // Determine which jobs the viewer has unlocked (creditS gate).
        // Job owners always see full details. Admins see full details.
        // Anonymous users and non-unlocked craftsmen see redacted previews.
        var unlockedJobIds = new HashSet<Guid>();
        if (viewerId.HasValue && !viewerIsAdmin)
        {
            var jobIds = jobs.Select(j => j.Id).ToList();
            var unlocked = await _creditService.GetUnlockedJobIdsAsync(viewerId.Value, jobIds, ct);
            unlockedJobIds = new HashSet<Guid>(unlocked);
        }

        var items = jobs.Select(j =>
        {
            // No viewer = anonymous browsing → show redacted preview.
            // viewerIsAdmin → full access. Job owner → full access.
            // Craftsman who unlocked → full access.
            bool isUnlocked = viewerIsAdmin
                || (viewerId.HasValue && j.CustomerId == viewerId.Value)
                || (viewerId.HasValue && unlockedJobIds.Contains(j.Id));
            return MapToDto(j, ratings, viewerLat, viewerLng, isUnlocked);
        }).ToList();

        return new PaginatedResponse<JobRequestDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PaginatedResponse<JobRequestDto>> GetJobRequestsForUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Jobs posted by this user (customer) OR jobs where this user placed a bid (craftsman)
        var query = _db.JobRequests
            .Include(j => j.Customer)
            .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
            .Where(j => j.CustomerId == userId || j.Bids.Any(b => b.CraftsmanId == userId));

        var totalCount = await query.CountAsync(ct);

        var jobs = await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var ratings = await FetchBidCraftsmanRatingsAsync(jobs, ct);
        return new PaginatedResponse<JobRequestDto>
        {
            Items = jobs.Select(j => MapToDto(j, ratings)).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id, Guid? viewerId = null, bool viewerIsAdmin = false, CancellationToken ct = default)
    {
        var j = await _db.JobRequests
            .Include(x => x.Customer)
            .Include(x => x.Bids).ThenInclude(b => b.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (j is null) return null;

        // No viewer context = internal service call → full access.
        // Viewer present = apply credit gate redaction.
        bool isUnlocked = !viewerId.HasValue // internal call, no viewer
            || viewerIsAdmin
            || j.CustomerId == viewerId.Value // job owner
            || await _creditService.IsJobUnlockedAsync(viewerId.Value, id);

        var ratings = await FetchBidCraftsmanRatingsAsync(new[] { j }, ct);
        return MapToDto(j, ratings, null, null, isUnlocked);
    }

    /// <summary>
    /// M9: single GROUP BY query returning the average review rating for every
    /// craftsman who has a bid on the given jobs. Before this helper, each bid
    /// in MapToDto triggered its own correlated SELECT AVG — 5-bid job → 5
    /// extra round-trips. After: one aggregate query regardless of job count.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, double>> FetchBidCraftsmanRatingsAsync(
        IReadOnlyCollection<JobRequest> jobs,
        CancellationToken ct = default)
    {
        var craftsmanIds = jobs
            .SelectMany(j => j.Bids.Select(b => b.CraftsmanId))
            .Distinct()
            .ToList();
        if (craftsmanIds.Count == 0)
            return new Dictionary<Guid, double>();

        return await _db.Reviews
            .AsNoTracking()
            .Where(r => craftsmanIds.Contains(r.CraftsmanId))
            .GroupBy(r => r.CraftsmanId)
            .Select(g => new { g.Key, Avg = g.Average(r => (double)r.Rating) })
            .ToDictionaryAsync(x => x.Key, x => x.Avg, ct);
    }

    public async Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request, CancellationToken ct = default)
    {
        // Credit gate: craftsman must unlock the job before placing a bid.
        var isUnlocked = await _creditService.IsJobUnlockedAsync(craftsmanId, jobRequestId);
        if (!isUnlocked)
            throw new InvalidOperationException("You must unlock this job before placing a bid.");

        var jobRequest = await _db.JobRequests.FindAsync(new object[] { jobRequestId }, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException("Job request is no longer open.");

        var existingBid = await _db.Bids
            .AnyAsync(b => b.JobRequestId == jobRequestId && b.CraftsmanId == craftsmanId, ct);
        if (existingBid)
            throw new InvalidOperationException("You have already placed a bid on this job request.");

        var bid = new Bid
        {
            Id = Guid.NewGuid(),
            JobRequestId = jobRequestId,
            CraftsmanId = craftsmanId,
            Price = request.Price,
            Message = request.Message,
            ProposedDate = request.ProposedDate?.UtcDateTime
        };

        _db.Bids.Add(bid);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Bids_JobRequestId_CraftsmanId") == true)
        {
            throw new InvalidOperationException("You have already placed a bid on this job request.");
        }

        var jobForNotify = await _db.JobRequests.AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct);
        if (jobForNotify is not null)
        {
            // Customer sees their posted jobs under /dashboard?tab=jobs.
            // (There is no standalone /jobs/{id} detail route on the frontend —
            // job/bid management is centralized in the dashboard tabs.)
            await _notifications.NotifyAsync(
                userId: jobForNotify.CustomerId,
                type: "bid.placed",
                title: "New bid on your job",
                body: request.Message,
                link: $"/dashboard?tab=jobs&highlight={jobRequestId}",
                metadata: new { jobRequestId, bidId = bid.Id, price = request.Price },
                alsoEmail: true);
        }

        // The craftsman has proven access (they unlocked + bid), so return full DTO.
        return await GetJobRequestByIdAsync(jobRequestId, viewerId: craftsmanId, ct: ct)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task<JobRequestDto> AcceptBidAsync(Guid jobRequestId, Guid bidId, Guid customerId, CancellationToken ct = default)
    {
        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.CustomerId != customerId)
            throw new UnauthorizedAccessException("Only the job poster can accept bids.");

        // H4 state guards — only Open jobs accept bids, and only Pending bids
        // can transition. Paired with the ConcurrencyStamp on JobRequest,
        // this blocks the double-accept race (customer double-clicks / two
        // tabs): even if both requests pass these checks in memory, the
        // second SaveChangesAsync hits a stale stamp and throws.
        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException(
                $"Cannot accept bids on a job whose status is {jobRequest.Status}.");

        var bid = jobRequest.Bids.FirstOrDefault(b => b.Id == bidId)
            ?? throw new KeyNotFoundException("Bid not found.");

        if (bid.Status != BidStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot accept a bid whose status is {bid.Status}.");

        bid.Status = BidStatus.Accepted;
        foreach (var other in jobRequest.Bids.Where(b => b.Id != bidId))
            other.Status = BidStatus.Rejected;

        jobRequest.Status = JobRequestStatus.InProgress;
        jobRequest.UpdatedAt = DateTime.UtcNow;
        // Bump the concurrency stamp explicitly so an in-flight racing
        // request that already read this row can't write over our change.
        jobRequest.ConcurrencyStamp = Guid.NewGuid();

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Lost the race. Surface as a plain idempotency conflict — the
            // controller can translate this to a 409, which a sensible
            // client retries as a fetch rather than blind re-submit.
            throw new InvalidOperationException(
                "Someone else accepted a bid on this job a moment ago. Refresh to see the current state.");
        }

        // Craftsmen see their bids under /dashboard?tab=bids.
        await _notifications.NotifyAsync(
            userId: bid.CraftsmanId,
            type: "bid.accepted",
            title: "Your bid was accepted",
            body: null,
            link: $"/dashboard?tab=bids&highlight={jobRequestId}",
            metadata: new { jobRequestId, bidId },
            alsoEmail: true,
            emailSubject: "Your CraftNow bid was accepted");

        foreach (var other in jobRequest.Bids.Where(b => b.Id != bidId))
        {
            await _notifications.NotifyAsync(
                userId: other.CraftsmanId,
                type: "bid.rejected",
                title: "Another craftsman was chosen for this job",
                link: $"/dashboard?tab=bids&highlight={jobRequestId}",
                metadata: new { jobRequestId, bidId = other.Id });
        }

        // Job owner (customer) always sees full details.
        return await GetJobRequestByIdAsync(jobRequestId, viewerId: customerId, ct: ct)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task<JobRequestDto> CompleteJobRequestAsync(Guid jobRequestId, Guid customerId, CancellationToken ct = default)
    {
        var jobRequest = await _db.JobRequests
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.CustomerId != customerId)
            throw new UnauthorizedAccessException("Only the job poster can complete this job.");

        // M10: single-source transition guard. Previously this was a hand-rolled
        // `Status != InProgress` check — now routes through StateMachines so
        // any future status addition (Paused, Disputed, …) only needs one edit.
        if (!StateMachines.CanTransition(jobRequest.Status, JobRequestStatus.Completed))
            throw new InvalidOperationException(
                $"Cannot complete a job whose status is {jobRequest.Status}.");

        jobRequest.Status = JobRequestStatus.Completed;
        jobRequest.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return await GetJobRequestByIdAsync(jobRequestId, viewerId: customerId, ct: ct)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task DeleteJobRequestAsync(Guid jobRequestId, Guid customerId, CancellationToken ct = default)
    {
        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.CustomerId != customerId)
            throw new UnauthorizedAccessException("Only the job poster can delete this job.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException("Only open job requests can be deleted.");

        _db.Bids.RemoveRange(jobRequest.Bids);
        _db.JobRequests.Remove(jobRequest);
        await _db.SaveChangesAsync(ct);
    }

    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings)
        => MapToDto(j, craftsmanRatings, null, null, true);

    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings, double? viewerLat, double? viewerLng)
        => MapToDto(j, craftsmanRatings, viewerLat, viewerLng, true);

    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings,
        double? viewerLat, double? viewerLng, bool isUnlocked)
    {
        double? distanceKm = null;
        if (viewerLat is { } vLat && viewerLng is { } vLng
            && j.Latitude is { } jLat && j.Longitude is { } jLng)
        {
            distanceKm = Haversine.DistanceKm(vLat, vLng, jLat, jLng);
        }

        if (!isUnlocked)
        {
            return new JobRequestDto
            {
                Id = j.Id,
                CustomerId = j.CustomerId,
                CustomerName = "", // redacted
                TradeType = j.TradeType,
                Description = j.Description.Length > 80
                    ? j.Description[..80] + "..."
                    : j.Description,
                SubCategory = j.SubCategory,
                Budget = null, // redacted — frontend shows budget range from trade/urgency context
                Status = j.Status,
                CreatedAt = j.CreatedAt,
                PreferredDate = j.PreferredDate,
                Address = ExtractDistrict(j.Address), // district only
                Urgency = j.Urgency,
                ContactPhone = null, // redacted
                ImageUrls = [], // redacted
                Latitude = null, // redacted
                Longitude = null, // redacted
                DistanceKm = distanceKm, // keep — uses viewer's coords, not job's exact location
                BidCount = j.Bids.Count,
                Bids = [], // redacted
                IsUnlocked = false,
                CreditsToUnlock = _creditService.CalculateUnlockCost(j.Budget),
            };
        }

        return new JobRequestDto
        {
            Id = j.Id,
            CustomerId = j.CustomerId,
            CustomerName = j.Customer.FullName,
            TradeType = j.TradeType,
            Description = j.Description,
            SubCategory = j.SubCategory,
            Budget = j.Budget,
            Status = j.Status,
            CreatedAt = j.CreatedAt,
            PreferredDate = j.PreferredDate,
            Address = j.Address,
            Urgency = j.Urgency,
            ContactPhone = j.ContactPhone,
            ImageUrls = j.ImageUrls,
            Latitude = j.Latitude,
            Longitude = j.Longitude,
            DistanceKm = distanceKm,
            BidCount = j.Bids.Count,
            Bids = j.Bids.Select(b => new BidDto
            {
                Id = b.Id,
                CraftsmanId = b.CraftsmanId,
                CraftsmanName = b.Craftsman.FullName,
                CraftsmanPhone = b.Craftsman.PhoneNumber ?? "",
                CraftsmanWhatsApp = b.Craftsman.WhatsAppLink,
                // M9: pulled from the pre-fetched GROUP BY aggregate — no per-bid subquery.
                CraftsmanRating = craftsmanRatings.GetValueOrDefault(b.CraftsmanId, 0),
                Price = b.Price,
                Message = b.Message,
                ProposedDate = b.ProposedDate,
                Status = b.Status,
                CreatedAt = b.CreatedAt
            }).ToList(),
            IsUnlocked = true,
            CreditsToUnlock = 0,
        };
    }

    /// <summary>Extract the first segment of the address (district) for redacted previews.</summary>
    private static string? ExtractDistrict(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var commaIdx = address.IndexOf(',');
        return commaIdx > 0 ? address[..commaIdx].Trim() : address.Trim();
    }
}
