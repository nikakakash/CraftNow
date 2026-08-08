using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;

    public ReviewService(ApplicationDbContext db) => _db = db;

    public async Task CreateReviewAsync(Guid reviewerId, Guid craftsmanId, CreateReviewRequest request, CancellationToken ct = default)
    {
        // H3: authorization — the reviewer must have a concrete relationship
        // with the craftsman before a review is allowed. The rule (per the
        // owner's "lenient" choice): either an Accepted/Completed booking
        // where the reviewer is the customer, OR an accepted bid on a
        // JobRequest the reviewer posted. This blocks the trivial review-
        // fraud attack where an anonymous hostile user posts 1-star reviews.
        if (!await ReviewerIsAuthorizedAsync(reviewerId, craftsmanId, request, ct))
        {
            throw new UnauthorizedAccessException(
                "You can only review a craftsman after an accepted booking or an accepted bid on one of your jobs.");
        }

        // Prevent duplicate reviews: one review per reviewer per booking/job.
        var exists = await _db.Reviews.AnyAsync(r =>
            r.ReviewerId == reviewerId && r.CraftsmanId == craftsmanId &&
            ((request.BookingId != null && r.BookingId == request.BookingId) ||
             (request.JobRequestId != null && r.JobRequestId == request.JobRequestId)), ct);
        if (exists)
            throw new InvalidOperationException("You have already reviewed this craftsman for this job.");

        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReviewerId = reviewerId,
            CraftsmanId = craftsmanId,
            BookingId = request.BookingId,
            JobRequestId = request.JobRequestId,
            Rating = request.Rating,
            Comment = request.Comment
        };

        _db.Reviews.Add(review);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException?.Message.Contains("IX_Reviews_ReviewerId_CraftsmanId_BookingId") == true ||
            ex.InnerException?.Message.Contains("IX_Reviews_ReviewerId_CraftsmanId_JobRequestId") == true)
        {
            throw new InvalidOperationException("You have already reviewed this craftsman for this job.");
        }
    }

    /// <summary>
    /// Verifies that the reviewer has concrete evidence of working with the
    /// craftsman — one of two paths:
    ///   (a) BookingId refers to an Accepted/Completed booking the reviewer
    ///       posted with this craftsman;
    ///   (b) JobRequestId refers to a job the reviewer posted, where this
    ///       craftsman's bid was Accepted.
    /// Both "Accepted" and "Completed" count on bookings because jobs often
    /// complete informally without the customer explicitly flipping status.
    /// </summary>
    private async Task<bool> ReviewerIsAuthorizedAsync(
        Guid reviewerId, Guid craftsmanId, CreateReviewRequest request, CancellationToken ct = default)
    {
        if (request.BookingId is { } bookingId)
        {
            var bookingOk = await _db.Bookings.AnyAsync(b =>
                b.Id == bookingId &&
                b.CustomerId == reviewerId &&
                b.CraftsmanId == craftsmanId &&
                (b.Status == BookingStatus.Accepted || b.Status == BookingStatus.Completed), ct);
            if (bookingOk) return true;
        }

        if (request.JobRequestId is { } jobId)
        {
            var jobOk = await _db.JobRequests.AnyAsync(j =>
                j.Id == jobId &&
                j.CustomerId == reviewerId &&
                j.Bids.Any(bid =>
                    bid.CraftsmanId == craftsmanId &&
                    bid.Status == BidStatus.Accepted), ct);
            if (jobOk) return true;
        }

        return false;
    }

    public async Task<PaginatedResponse<ReviewDto>> GetReviewsForCraftsmanAsync(
        Guid craftsmanId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Reviews
            .AsNoTracking()
            .Where(r => r.CraftsmanId == craftsmanId);

        var totalCount = await query.CountAsync(ct);

        // Projected in SQL rather than materialising entities and mapping after —
        // the reviewer's name is the only thing needed off the navigation property.
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                ReviewerName = r.Reviewer.FirstName + " " + r.Reviewer.LastName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);

        return new PaginatedResponse<ReviewDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
