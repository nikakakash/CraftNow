namespace CraftNow.API.Services;

public interface IReviewService
{
    Task CreateReviewAsync(Guid reviewerId, Guid craftsmanId, Models.DTOs.Review.CreateReviewRequest request);
    Task<List<Models.DTOs.Review.ReviewDto>> GetReviewsForCraftsmanAsync(Guid craftsmanId);
}
