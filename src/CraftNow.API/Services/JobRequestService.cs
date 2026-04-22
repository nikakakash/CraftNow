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

    public JobRequestService(ApplicationDbContext db, INotificationService notifications, IGeocoder geocoder)
    {
        _db = db;
        _notifications = notifications;
        _geocoder = geocoder;
    }

    public async Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request)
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
        await _db.SaveChangesAsync();

        return await GetJobRequestByIdAsync(jobRequest.Id)
               ?? throw new InvalidOperationException("Failed to create job request.");
    }

    public async Task<PaginatedResponse<JobRequestDto>> GetOpenJobRequestsAsync(
        TradeType? trade = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        double? viewerLat = null,
        double? viewerLng = null)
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

        var totalCount = await query.CountAsync();

        var jobs = await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var ratings = await FetchBidCraftsmanRatingsAsync(jobs);
        var items = jobs.Select(j => MapToDto(j, ratings, viewerLat, viewerLng)).ToList();

        return new PaginatedResponse<JobRequestDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<List<JobRequestDto>> GetJobRequestsForUserAsync(Guid userId)
    {
        // Jobs posted by this user (customer) OR jobs where this user placed a bid (craftsman)
        var jobs = await _db.JobRequests
            .Include(j => j.Customer)
            .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
            .Where(j => j.CustomerId == userId || j.Bids.Any(b => b.CraftsmanId == userId))
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();

        var ratings = await FetchBidCraftsmanRatingsAsync(jobs);
        return jobs.Select(j => MapToDto(j, ratings)).ToList();
    }

    public async Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id)
    {
        var j = await _db.JobRequests
            .Include(x => x.Customer)
            .Include(x => x.Bids).ThenInclude(b => b.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (j is null) return null;
        var ratings = await FetchBidCraftsmanRatingsAsync(new[] { j });
        return MapToDto(j, ratings);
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

    public async Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request)
    {
        var jobRequest = await _db.JobRequests.FindAsync(jobRequestId)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException("Job request is no longer open.");

        var existingBid = await _db.Bids
            .AnyAsync(b => b.JobRequestId == jobRequestId && b.CraftsmanId == craftsmanId);
        if (existingBid)
            throw new InvalidOperationException("You have already placed a bid on this job request.");

        var bid = new Bid
        {
            Id = Guid.NewGuid(),
            JobRequestId = jobRequestId,
            CraftsmanId = craftsmanId,
            Price = request.Price,
            Message = request.Message,
            ProposedDate = request.ProposedDate
        };

        _db.Bids.Add(bid);
        await _db.SaveChangesAsync();

        var jobForNotify = await _db.JobRequests.AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobRequestId);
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

        return await GetJobRequestByIdAsync(jobRequestId)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task<JobRequestDto> AcceptBidAsync(Guid jobRequestId, Guid bidId, Guid customerId)
    {
        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId)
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
            await _db.SaveChangesAsync();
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

        return await GetJobRequestByIdAsync(jobRequestId)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task<JobRequestDto> CompleteJobRequestAsync(Guid jobRequestId, Guid customerId)
    {
        var jobRequest = await _db.JobRequests
            .FirstOrDefaultAsync(j => j.Id == jobRequestId)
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
        await _db.SaveChangesAsync();

        return await GetJobRequestByIdAsync(jobRequestId)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    public async Task DeleteJobRequestAsync(Guid jobRequestId, Guid customerId)
    {
        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.CustomerId != customerId)
            throw new UnauthorizedAccessException("Only the job poster can delete this job.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException("Only open job requests can be deleted.");

        _db.Bids.RemoveRange(jobRequest.Bids);
        _db.JobRequests.Remove(jobRequest);
        await _db.SaveChangesAsync();
    }

    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings)
        => MapToDto(j, craftsmanRatings, null, null);

    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings, double? viewerLat, double? viewerLng)
    {
        double? distanceKm = null;
        if (viewerLat is { } vLat && viewerLng is { } vLng
            && j.Latitude is { } jLat && j.Longitude is { } jLng)
        {
            distanceKm = Haversine.DistanceKm(vLat, vLng, jLat, jLng);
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
            }).ToList()
        };
    }
}
