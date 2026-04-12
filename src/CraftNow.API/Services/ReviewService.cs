using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;

    public ReviewService(ApplicationDbContext db) => _db = db;

    public async Task CreateReviewAsync(Guid reviewerId, Guid craftsmanId, CreateReviewRequest request)
    {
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
        await _db.SaveChangesAsync();
    }

    public async Task<List<ReviewDto>> GetReviewsForCraftsmanAsync(Guid craftsmanId)
    {
        var reviews = await _db.Reviews
            .Include(r => r.Reviewer)
            .Where(r => r.CraftsmanId == craftsmanId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return reviews.Select(r => new ReviewDto
        {
            Id = r.Id,
            ReviewerName = r.Reviewer.FullName,
            Rating = r.Rating,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        }).ToList();
    }
}
