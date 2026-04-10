using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService) => _favoriteService = favoriteService;

    [HttpPost("{craftsmanId:guid}")]
    public async Task<ActionResult> ToggleFavorite(Guid craftsmanId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var added = await _favoriteService.ToggleFavoriteAsync(userId, craftsmanId);
        return Ok(new { favorited = added });
    }

    [HttpGet]
    public async Task<ActionResult<List<CraftsmanProfileDto>>> GetFavorites()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var favorites = await _favoriteService.GetFavoritesAsync(userId);
        return Ok(favorites);
    }
}
