namespace CraftNow.API.Services;

public interface IReviewService
{
    Task CreateReviewAsync(Guid reviewerId, Guid craftsmanId, Models.DTOs.Review.CreateReviewRequest request, CancellationToken ct = default);
    Task<List<Models.DTOs.Review.ReviewDto>> GetReviewsForCraftsmanAsync(Guid craftsmanId, CancellationToken ct = default);
}
