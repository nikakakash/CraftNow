using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure;
using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Infrastructure.Security;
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
    private readonly int _maxApplicants;

    public JobRequestService(ApplicationDbContext db, INotificationService notifications, IGeocoder geocoder, ICreditService creditService, IConfiguration configuration)
    {
        _db = db;
        _notifications = notifications;
        _geocoder = geocoder;
        _creditService = creditService;
        _maxApplicants = configuration.GetValue<int?>("JobRequests:MaxApplicants") ?? 5;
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
            bool isOwnerOrAdmin = viewerIsAdmin || (viewerId.HasValue && j.CustomerId == viewerId.Value);
            bool viewerHasDeal = viewerId.HasValue && unlockedJobIds.Contains(j.Id);
            return MapToDto(j, ratings, viewerLat, viewerLng, viewerId, isOwnerOrAdmin, viewerHasDeal);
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

        // The user is the owner of some of these jobs and a craftsman-applicant on others.
        // Owners see full detail; applicants see contact only once their deal is sealed.
        var jobIds = jobs.Select(j => j.Id).ToList();
        var unlocked = new HashSet<Guid>(await _creditService.GetUnlockedJobIdsAsync(userId, jobIds, ct));

        return new PaginatedResponse<JobRequestDto>
        {
            Items = jobs.Select(j =>
            {
                bool isOwner = j.CustomerId == userId;
                bool viewerHasDeal = unlocked.Contains(j.Id);
                return MapToDto(j, ratings, null, null, userId, isOwner, viewerHasDeal);
            }).ToList(),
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

        // No viewer context = internal service call → full access (owner-equivalent).
        bool isOwnerOrAdmin = !viewerId.HasValue || viewerIsAdmin || j.CustomerId == viewerId.Value;
        bool viewerHasDeal = viewerId.HasValue && await _creditService.IsJobUnlockedAsync(viewerId.Value, id);

        var ratings = await FetchBidCraftsmanRatingsAsync(new[] { j }, ct);
        return MapToDto(j, ratings, null, null, viewerId, isOwnerOrAdmin, viewerHasDeal);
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
        // Verification gate: unverified craftsmen cannot bid on jobs.
        var craftsman = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == craftsmanId, ct)
            ?? throw new KeyNotFoundException("Craftsman not found.");
        if (!craftsman.IsVerified)
            throw new InvalidOperationException("Your profile must be verified before you can bid on jobs.");

        // Applying is FREE in the offer model — no credit gate. Coins are charged
        // only when the craftsman later accepts an offer the client sends them.
        var jobRequest = await _db.JobRequests.FindAsync(new object[] { jobRequestId }, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException("Job request is no longer open.");

        var existingBid = await _db.Bids
            .AnyAsync(b => b.JobRequestId == jobRequestId && b.CraftsmanId == craftsmanId, ct);
        if (existingBid)
            throw new InvalidOperationException("You have already applied to this job.");

        // Cap: only the first N craftsmen may apply, so leads stay competitive
        // and clients aren't flooded. Configurable via JobRequests:MaxApplicants.
        var applicantCount = await _db.Bids.CountAsync(b => b.JobRequestId == jobRequestId, ct);
        if (applicantCount >= _maxApplicants)
            throw new InvalidOperationException($"This job has reached its limit of {_maxApplicants} applicants.");

        var bid = new Bid
        {
            Id = Guid.NewGuid(),
            JobRequestId = jobRequestId,
            CraftsmanId = craftsmanId,
            Price = request.Price,
            // Anti-bypass: strip any contact info the craftsman tried to embed in their pitch.
            Message = ContactInfoRedactor.Redact(request.Message),
            ProposedDate = request.ProposedDate?.UtcDateTime,
            Status = BidStatus.Pending,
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
                title: "New application on your job",
                body: bid.Message,
                link: $"/dashboard?tab=jobs&highlight={jobRequestId}",
                metadata: new { jobRequestId, bidId = bid.Id, price = request.Price },
                alsoEmail: true);
        }

        // The craftsman has proven access (they unlocked + bid), so return full DTO.
        return await GetJobRequestByIdAsync(jobRequestId, viewerId: craftsmanId, ct: ct)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    /// <summary>
    /// Client sends an offer to ONE selected applicant. Only one offer may be
    /// outstanding per job at a time — the client must wait for an accept/decline
    /// before offering someone else. No coins move here; the charge happens when
    /// the craftsman accepts (see <see cref="RespondToOfferAsync"/>).
    /// </summary>
    public async Task<JobRequestDto> SendOfferAsync(Guid jobRequestId, Guid bidId, Guid customerId, CancellationToken ct = default)
    {
        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        if (jobRequest.CustomerId != customerId)
            throw new UnauthorizedAccessException("Only the job poster can send offers.");

        if (jobRequest.Status != JobRequestStatus.Open)
            throw new InvalidOperationException(
                $"Cannot send offers on a job whose status is {jobRequest.Status}.");

        var bid = jobRequest.Bids.FirstOrDefault(b => b.Id == bidId)
            ?? throw new KeyNotFoundException("Applicant not found.");

        // One outstanding offer at a time.
        if (jobRequest.Bids.Any(b => b.Status == BidStatus.Offered))
            throw new InvalidOperationException(
                "You already have an outstanding offer on this job. Wait for a response before offering someone else.");

        if (!StateMachines.CanTransition(bid.Status, BidStatus.Offered))
            throw new InvalidOperationException(
                $"Cannot send an offer to an applicant whose status is {bid.Status}.");

        bid.Status = BidStatus.Offered;
        jobRequest.UpdatedAt = DateTime.UtcNow;
        jobRequest.ConcurrencyStamp = Guid.NewGuid();
        await _db.SaveChangesAsync(ct);

        await _notifications.NotifyAsync(
            userId: bid.CraftsmanId,
            type: "offer.received",
            title: "You received an offer",
            body: "A client wants to hire you. Accept to unlock their contact details.",
            link: $"/dashboard?tab=bids&highlight={jobRequestId}",
            metadata: new { jobRequestId, bidId },
            alsoEmail: true,
            emailSubject: "You received a CraftNow offer");

        return await GetJobRequestByIdAsync(jobRequestId, viewerId: customerId, ct: ct)
               ?? throw new InvalidOperationException("Failed to retrieve job request.");
    }

    /// <summary>
    /// Craftsman accepts or declines the client's offer. On <c>accept</c>, coins are
    /// charged (which creates the JobUnlock that reveals contact details), the deal is
    /// sealed, other applicants are rejected, and the job moves to InProgress. On decline,
    /// nothing is charged and the client is free to offer another applicant.
    /// </summary>
    public async Task<JobRequestDto> RespondToOfferAsync(Guid jobRequestId, Guid bidId, Guid craftsmanId, bool accept, CancellationToken ct = default)
    {
        // Verification gate: unverified craftsmen cannot accept offers.
        var craftsman = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == craftsmanId, ct)
            ?? throw new KeyNotFoundException("Craftsman not found.");
        if (!craftsman.IsVerified)
            throw new InvalidOperationException("Your profile must be verified before you can accept offers.");

        var jobRequest = await _db.JobRequests
            .Include(j => j.Bids)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        var bid = jobRequest.Bids.FirstOrDefault(b => b.Id == bidId)
            ?? throw new KeyNotFoundException("Offer not found.");

        if (bid.CraftsmanId != craftsmanId)
            throw new UnauthorizedAccessException("This offer isn't yours.");

        if (bid.Status != BidStatus.Offered)
            throw new InvalidOperationException(
                $"There is no active offer to respond to (status: {bid.Status}).");

        if (!accept)
        {
            bid.Status = BidStatus.Declined;
            jobRequest.UpdatedAt = DateTime.UtcNow;
            jobRequest.ConcurrencyStamp = Guid.NewGuid();
            await _db.SaveChangesAsync(ct);

            await _notifications.NotifyAsync(
                userId: jobRequest.CustomerId,
                type: "offer.declined",
                title: "Your offer was declined",
                body: "You can send the offer to another applicant.",
                link: $"/dashboard?tab=jobs&highlight={jobRequestId}",
                metadata: new { jobRequestId, bidId });

            return await GetJobRequestByIdAsync(jobRequestId, viewerId: craftsmanId, ct: ct)
                   ?? throw new InvalidOperationException("Failed to retrieve job request.");
        }

        // Accept path. Charge coins FIRST — this throws on insufficient balance
        // (nothing mutated) and creates the JobUnlock that reveals contact details.
        // It runs its own Serializable transaction (see CreditService).
        await _creditService.ChargeOfferAcceptAsync(craftsmanId, jobRequestId, ct);

        bid.Status = BidStatus.Accepted;
        foreach (var other in jobRequest.Bids.Where(b => b.Id != bidId && b.Status != BidStatus.Rejected))
            other.Status = BidStatus.Rejected;

        jobRequest.Status = JobRequestStatus.InProgress;
        jobRequest.UpdatedAt = DateTime.UtcNow;
        jobRequest.ConcurrencyStamp = Guid.NewGuid();

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                "This job changed a moment ago. Refresh to see the current state.");
        }

        await _notifications.NotifyAsync(
            userId: jobRequest.CustomerId,
            type: "offer.accepted",
            title: "Your offer was accepted!",
            body: "Contact details are now shared — reach out to arrange the job.",
            link: $"/dashboard?tab=jobs&highlight={jobRequestId}",
            metadata: new { jobRequestId, bidId },
            alsoEmail: true,
            emailSubject: "Your CraftNow offer was accepted");

        foreach (var other in jobRequest.Bids.Where(b => b.Id != bidId && b.Status == BidStatus.Rejected))
        {
            await _notifications.NotifyAsync(
                userId: other.CraftsmanId,
                type: "bid.rejected",
                title: "Another craftsman was chosen for this job",
                link: $"/dashboard?tab=bids&highlight={jobRequestId}",
                metadata: new { jobRequestId, bidId = other.Id });
        }

        return await GetJobRequestByIdAsync(jobRequestId, viewerId: craftsmanId, ct: ct)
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

    // Full-access convenience overload (owner/admin/internal call, no distance).
    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings)
        => MapToDto(j, craftsmanRatings, null, null, viewerId: null, isOwnerOrAdmin: true, viewerHasDeal: false);

    /// <summary>
    /// Maps a job to its DTO with offer-model redaction. The "enticing" fields —
    /// category, <b>budget</b>, description (contact-masked), <b>photos</b>, district,
    /// applicant count — are always visible so craftsmen can evaluate opportunities.
    /// Only direct <b>contact</b> (customer name, phone, exact address/coords) is gated
    /// behind a sealed deal (<paramref name="viewerHasDeal"/>) or owner/admin access.
    /// Per-bid craftsman contact is revealed only on the <see cref="BidStatus.Accepted"/> bid.
    /// </summary>
    private JobRequestDto MapToDto(JobRequest j, IReadOnlyDictionary<Guid, double> craftsmanRatings,
        double? viewerLat, double? viewerLng, Guid? viewerId, bool isOwnerOrAdmin, bool viewerHasDeal)
    {
        double? distanceKm = null;
        if (viewerLat is { } vLat && viewerLng is { } vLng
            && j.Latitude is { } jLat && j.Longitude is { } jLng)
        {
            distanceKm = Haversine.DistanceKm(vLat, vLng, jLat, jLng);
        }

        bool canSeeContact = isOwnerOrAdmin || viewerHasDeal;

        // Which applicants the viewer may see: owner/admin review everyone; a craftsman
        // sees only their own application; anonymous browsers see none.
        IEnumerable<Bid> visibleBids = isOwnerOrAdmin
            ? j.Bids
            : viewerId.HasValue
                ? j.Bids.Where(b => b.CraftsmanId == viewerId.Value)
                : [];

        var bids = visibleBids.Select(b =>
        {
            // Craftsman's own contact is theirs to see; otherwise only the accepted bid reveals it.
            bool revealCraftsman = b.Status == BidStatus.Accepted
                || (viewerId.HasValue && b.CraftsmanId == viewerId.Value);
            return new BidDto
            {
                Id = b.Id,
                CraftsmanId = b.CraftsmanId,
                CraftsmanName = b.Craftsman.FullName,
                CraftsmanPhone = revealCraftsman ? (b.Craftsman.PhoneNumber ?? "") : "",
                CraftsmanWhatsApp = revealCraftsman ? b.Craftsman.WhatsAppLink : "",
                // M9: pulled from the pre-fetched GROUP BY aggregate — no per-bid subquery.
                CraftsmanRating = craftsmanRatings.GetValueOrDefault(b.CraftsmanId, 0),
                Price = b.Price,
                Message = b.Status == BidStatus.Accepted ? b.Message : ContactInfoRedactor.Redact(b.Message),
                ProposedDate = b.ProposedDate,
                Status = b.Status,
                CreatedAt = b.CreatedAt
            };
        }).ToList();

        return new JobRequestDto
        {
            Id = j.Id,
            CustomerId = j.CustomerId,
            CustomerName = canSeeContact ? j.Customer.FullName : "", // identity gated until the deal
            TradeType = j.TradeType,
            // Description stays visible (contact-masked pre-deal) so craftsmen can evaluate the job.
            Description = canSeeContact ? j.Description : ContactInfoRedactor.Redact(j.Description),
            SubCategory = j.SubCategory,
            Budget = j.Budget,           // shown — the offered price is what draws craftsmen in
            Status = j.Status,
            CreatedAt = j.CreatedAt,
            PreferredDate = j.PreferredDate,
            Address = canSeeContact ? j.Address : ExtractDistrict(j.Address), // general location until the deal
            Urgency = j.Urgency,
            ContactPhone = canSeeContact ? j.ContactPhone : null, // gated
            ImageUrls = j.ImageUrls,     // client photos shown
            Latitude = canSeeContact ? j.Latitude : null,
            Longitude = canSeeContact ? j.Longitude : null,
            DistanceKm = distanceKm,     // uses viewer's coords, not the job's exact location
            BidCount = j.Bids.Count,
            Bids = bids,
            IsUnlocked = canSeeContact,
            // What accepting an offer on THIS job would cost the viewer. Value-scaled by budget,
            // and 0 once they already have access (owner, admin, or already charged). The client
            // uses this for the button label and the affordability check — never a global flat cost.
            AcceptCost = canSeeContact ? 0 : _creditService.CalculateUnlockCost(j.Budget),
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
