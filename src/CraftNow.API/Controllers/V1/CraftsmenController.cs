using Microsoft.AspNetCore.Mvc;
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
}
