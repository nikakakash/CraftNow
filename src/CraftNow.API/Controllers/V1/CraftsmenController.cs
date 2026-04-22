using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class CraftsmenController : ControllerBase
{
    private readonly ICraftsmanService _craftsmanService;

    public CraftsmenController(ICraftsmanService craftsmanService) => _craftsmanService = craftsmanService;

    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<CraftsmanProfileDto>>> GetCraftsmen(
        [FromQuery] TradeType? trade,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var craftsmen = await _craftsmanService.GetCraftsmenAsync(trade, search, page, pageSize);
        return Ok(craftsmen);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CraftsmanProfileDto>> GetCraftsman(Guid id)
    {
        var craftsman = await _craftsmanService.GetCraftsmanByIdAsync(id);
        if (craftsman is null) return NotFound();
        return Ok(craftsman);
    }

    /// <summary>
    /// Public discovery-map pin list. Returns only craftsmen who've opted in
    /// (Static mode with a workshop coord, OR Live mode with a non-expired TTL).
    /// Coordinates are server-side jittered to ~250m via <c>MapCoordJitter</c>.
    /// Unpaginated — the map renders all matching pins in one pass.
    /// </summary>
    [HttpGet("map")]
    [AllowAnonymous]
    // M2: 30 req/min/IP. Legitimate map browsing fits easily; scrapers hitting
    // the endpoint every second to build a craftsman-location dataset get cut
    // off at 30 and 429. Anonymous partition so a multi-IP botnet is the only
    // way to harvest at scale — at which point we'd see it in logs.
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<List<CraftsmanMapPinDto>>> GetMapPins(
        [FromQuery] TradeType? trade,
        [FromQuery] bool verifiedOnly = false,
        [FromQuery] bool availableOnly = false)
    {
        var ct = HttpContext?.RequestAborted ?? CancellationToken.None;
        var pins = await _craftsmanService.GetMapPinsAsync(trade, verifiedOnly, availableOnly, ct);
        return Ok(pins);
    }

    /// <summary>
    /// Live-presence heartbeat. Called by the craftsman's browser every ~5 min
    /// while "Go online" is toggled on. Rejects with 403 when the caller isn't
    /// in Live mode — a safety net for stale clients or post-revocation tokens.
    /// Rate-limited under the <c>"messaging"</c> policy (30 req/min/user).
    /// </summary>
    [HttpPost("me/presence")]
    [Authorize]
    [EnableRateLimiting("messaging")]
    public async Task<ActionResult> UpdatePresence([FromBody] UpdatePresenceRequest request)
    {
        var ct = HttpContext?.RequestAborted ?? CancellationToken.None;
        var userId = GetUserId();
        var result = await _craftsmanService.UpdatePresenceAsync(userId, request.Latitude, request.Longitude, ct);

        return result switch
        {
            ICraftsmanService.PresenceUpdateResult.Success => NoContent(),
            ICraftsmanService.PresenceUpdateResult.NotFound => NotFound(),
            ICraftsmanService.PresenceUpdateResult.NotLiveMode => Forbid(),
            _ => StatusCode(StatusCodes.Status500InternalServerError),
        };
    }

    /// <summary>Explicit toggle-off. Also called via <c>navigator.sendBeacon</c> on tab close.</summary>
    [HttpPost("me/presence/offline")]
    [Authorize]
    public async Task<ActionResult> GoOffline()
    {
        var ct = HttpContext?.RequestAborted ?? CancellationToken.None;
        var userId = GetUserId();
        var result = await _craftsmanService.GoOfflineAsync(userId, ct);
        return result == ICraftsmanService.PresenceUpdateResult.NotFound ? NotFound() : NoContent();
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
