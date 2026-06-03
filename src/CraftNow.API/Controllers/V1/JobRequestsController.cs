using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class JobRequestsController : ControllerBase
{
    private readonly IJobRequestService _jobRequestService;
    private readonly ApplicationDbContext _db;

    public JobRequestsController(IJobRequestService jobRequestService, ApplicationDbContext db)
    {
        _jobRequestService = jobRequestService;
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<JobRequestDto>>> GetOpenJobRequests(
        [FromQuery] TradeType? trade,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        // If the viewer is an authenticated craftsman with a service location set, populate
        // DistanceKm on each job so the frontend can show "X.X km away" badges. Anonymous
        // viewers and craftsmen without a service location set see null distances.
        double? viewerLat = null;
        double? viewerLng = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = GetUserId();
            var coords = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.ServiceLatitude, u.ServiceLongitude })
                .FirstOrDefaultAsync();
            viewerLat = coords?.ServiceLatitude;
            viewerLng = coords?.ServiceLongitude;
        }

        Guid? viewerId = null;
        bool viewerIsAdmin = false;
        if (User.Identity?.IsAuthenticated == true)
        {
            viewerId = GetUserId();
            viewerIsAdmin = User.IsInRole("Admin");
        }

        var jobs = await _jobRequestService.GetOpenJobRequestsAsync(
            trade, search, page, pageSize, viewerLat, viewerLng, viewerId, viewerIsAdmin);
        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobRequestDto>> GetJobRequest(Guid id)
    {
        Guid? viewerId = null;
        bool viewerIsAdmin = false;
        if (User.Identity?.IsAuthenticated == true)
        {
            viewerId = GetUserId();
            viewerIsAdmin = User.IsInRole("Admin");
        }

        var job = await _jobRequestService.GetJobRequestByIdAsync(id, viewerId, viewerIsAdmin);
        if (job is null) return NotFound();
        return Ok(job);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<ActionResult<PaginatedResponse<JobRequestDto>>> GetMyJobRequests(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        var jobs = await _jobRequestService.GetJobRequestsForUserAsync(userId, page, pageSize);
        return Ok(jobs);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<JobRequestDto>> CreateJobRequest([FromBody] CreateJobRequestDto request)
    {
        var userId = GetUserId();
        var job = await _jobRequestService.CreateJobRequestAsync(userId, request);
        return CreatedAtAction(nameof(GetJobRequest), new { id = job.Id }, job);
    }

    [Authorize]
    [HttpPost("{id:guid}/bids")]
    public async Task<ActionResult<JobRequestDto>> CreateBid(Guid id, [FromBody] CreateBidRequest request)
    {
        var userId = GetUserId();
        try
        {
            var job = await _jobRequestService.CreateBidAsync(id, userId, request);
            return Ok(job);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Client sends an offer to one selected applicant.</summary>
    [Authorize]
    [HttpPost("{jobId:guid}/bids/{bidId:guid}/offer")]
    public async Task<ActionResult<JobRequestDto>> SendOffer(Guid jobId, Guid bidId)
    {
        var userId = GetUserId();
        try
        {
            var job = await _jobRequestService.SendOfferAsync(jobId, bidId, userId);
            return Ok(job);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Craftsman accepts (charges coins, reveals contact) or declines the client's offer.</summary>
    [Authorize]
    [HttpPost("{jobId:guid}/bids/{bidId:guid}/respond")]
    public async Task<ActionResult<JobRequestDto>> RespondToOffer(Guid jobId, Guid bidId, [FromBody] OfferResponseRequest request)
    {
        var userId = GetUserId();
        try
        {
            var job = await _jobRequestService.RespondToOfferAsync(jobId, bidId, userId, request.Accept);
            return Ok(job);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<JobRequestDto>> CompleteJob(Guid id)
    {
        var userId = GetUserId();
        try
        {
            var job = await _jobRequestService.CompleteJobRequestAsync(id, userId);
            return Ok(job);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteJob(Guid id)
    {
        var userId = GetUserId();
        try
        {
            await _jobRequestService.DeleteJobRequestAsync(id, userId);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
