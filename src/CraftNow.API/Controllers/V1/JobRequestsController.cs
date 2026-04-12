using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public JobRequestsController(IJobRequestService jobRequestService) => _jobRequestService = jobRequestService;

    [HttpGet]
    public async Task<ActionResult<PaginatedResponse<JobRequestDto>>> GetOpenJobRequests(
        [FromQuery] TradeType? trade,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var jobs = await _jobRequestService.GetOpenJobRequestsAsync(trade, search, page, pageSize);
        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobRequestDto>> GetJobRequest(Guid id)
    {
        var job = await _jobRequestService.GetJobRequestByIdAsync(id);
        if (job is null) return NotFound();
        return Ok(job);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<ActionResult<List<JobRequestDto>>> GetMyJobRequests()
    {
        var userId = GetUserId();
        var jobs = await _jobRequestService.GetJobRequestsForUserAsync(userId);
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

    [Authorize]
    [HttpPost("{jobId:guid}/bids/{bidId:guid}/accept")]
    public async Task<ActionResult<JobRequestDto>> AcceptBid(Guid jobId, Guid bidId)
    {
        var userId = GetUserId();
        try
        {
            var job = await _jobRequestService.AcceptBidAsync(jobId, bidId, userId);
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
