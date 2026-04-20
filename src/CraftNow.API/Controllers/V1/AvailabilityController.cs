using System.Security.Claims;
using CraftNow.API.Models.DTOs.Scheduling;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/availability")]
public class AvailabilityController : ControllerBase
{
    private readonly IAvailabilityService _availability;

    public AvailabilityController(IAvailabilityService availability)
    {
        _availability = availability;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpGet("craftsmen/{craftsmanId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<AvailabilitySlotDto>>> Get(Guid craftsmanId, CancellationToken ct)
        => Ok(await _availability.GetSlotsAsync(craftsmanId, ct));

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult> SetMine([FromBody] SetAvailabilityRequest request, CancellationToken ct)
    {
        await _availability.SetSlotsAsync(CurrentUserId, request, ct);
        return NoContent();
    }

    [HttpGet("me/time-off")]
    [Authorize]
    public async Task<ActionResult<List<TimeOffDto>>> MyTimeOff(CancellationToken ct)
        => Ok(await _availability.GetTimeOffAsync(CurrentUserId, ct));

    [HttpPost("me/time-off")]
    [Authorize]
    public async Task<ActionResult<TimeOffDto>> CreateMyTimeOff([FromBody] CreateTimeOffRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _availability.CreateTimeOffAsync(CurrentUserId, request, ct);
            return Ok(dto);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("me/time-off/{id:guid}")]
    [Authorize]
    public async Task<ActionResult> DeleteMyTimeOff(Guid id, CancellationToken ct)
    {
        await _availability.DeleteTimeOffAsync(CurrentUserId, id, ct);
        return NoContent();
    }
}
