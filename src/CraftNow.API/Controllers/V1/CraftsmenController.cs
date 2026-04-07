using Microsoft.AspNetCore.Mvc;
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
    public async Task<ActionResult<List<CraftsmanProfileDto>>> GetCraftsmen([FromQuery] TradeType? trade)
    {
        var craftsmen = await _craftsmanService.GetCraftsmenAsync(trade);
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
