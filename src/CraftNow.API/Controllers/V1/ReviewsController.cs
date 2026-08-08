using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/craftsmen/{craftsmanId:guid}/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService) => _reviewService = reviewService;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PaginatedResponse<ReviewDto>>> GetReviews(
        Guid craftsmanId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var reviews = await _reviewService.GetReviewsForCraftsmanAsync(craftsmanId, page, pageSize, ct);
        return Ok(reviews);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult> CreateReview(Guid craftsmanId, [FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        try
        {
            await _reviewService.CreateReviewAsync(userId, craftsmanId, request, ct);
            return Ok(new { message = "Review submitted successfully." });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
