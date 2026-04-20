using System.Security.Claims;
using CraftNow.API.Models.DTOs.Payments;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentsService _payments;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IPaymentsService payments, ILogger<PaymentsController> logger)
    {
        _payments = payments;
        _logger = logger;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<PaymentDto>> Create([FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _payments.CreateForBookingAsync(CurrentUserId, request, ct);
            return Ok(dto);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<PaymentDto>> Get(Guid id, CancellationToken ct)
    {
        try
        {
            var dto = await _payments.GetAsync(id, CurrentUserId, ct);
            return dto is null ? NotFound() : Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("booking/{bookingId:guid}")]
    [Authorize]
    public async Task<ActionResult<List<PaymentDto>>> ListForBooking(Guid bookingId, CancellationToken ct)
    {
        try
        {
            var rows = await _payments.ListForBookingAsync(bookingId, CurrentUserId, ct);
            return Ok(rows);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("my")]
    [Authorize]
    public async Task<ActionResult<List<PaymentDto>>> ListMine(CancellationToken ct)
    {
        var rows = await _payments.ListForUserAsync(CurrentUserId, ct);
        return Ok(rows);
    }

    [HttpPost("refund")]
    [Authorize]
    public async Task<ActionResult> RequestRefund([FromBody] RefundRequestDto request, CancellationToken ct)
    {
        try
        {
            var refund = await _payments.RequestRefundAsync(CurrentUserId, request, ct);
            return Ok(new { id = refund.Id, status = refund.Status.ToString() });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>
    /// Public webhook endpoint (no auth) — signature verified by the active <c>IPaymentGateway</c>.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<ActionResult> Webhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        var signature = Request.Headers["X-Payment-Signature"].ToString();

        var ok = await _payments.HandleWebhookAsync(payload, signature, ct);
        if (!ok)
        {
            _logger.LogWarning("Payment webhook rejected.");
            return BadRequest();
        }
        return NoContent();
    }
}
