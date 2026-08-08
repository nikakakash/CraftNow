using CraftNow.API.Models.DTOs;

namespace CraftNow.API.Services;

public interface IReviewService
{
    Task CreateReviewAsync(Guid reviewerId, Guid craftsmanId, Models.DTOs.Review.CreateReviewRequest request, CancellationToken ct = default);

    /// <summary>
    /// Newest-first page of a craftsman's reviews. Paginated because this is an
    /// anonymous public endpoint — it previously returned every review ever written
    /// for a craftsman on each profile view.
    /// </summary>
    Task<PaginatedResponse<Models.DTOs.Review.ReviewDto>> GetReviewsForCraftsmanAsync(
        Guid craftsmanId, int page = 1, int pageSize = 20, CancellationToken ct = default);
}
