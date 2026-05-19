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
    public async Task<ActionResult<List<PaymentDto>>> ListMine([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var rows = await _payments.ListForUserAsync(CurrentUserId, page, pageSize, ct);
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
    /// Public webhook endpoint (no auth) — verified by the active <c>IPaymentGateway</c>.
    /// BOG iPay sends <c>application/x-www-form-urlencoded</c> callbacks and requires HTTP 200.
    /// Other gateways may send JSON — we handle both by reading the raw body when the
    /// content type is not form-urlencoded, or serializing form fields otherwise.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    [RequestSizeLimit(1_048_576)]
    public async Task<ActionResult> Webhook(CancellationToken ct)
    {
        string payload;

        if (Request.HasFormContentType)
        {
            // BOG iPay sends application/x-www-form-urlencoded
            var form = await Request.ReadFormAsync(ct);
            payload = string.Join("&",
                form.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value.ToString())}"));
        }
        else
        {
            // Fallback for JSON-based gateways
            using var reader = new StreamReader(Request.Body);
            payload = await reader.ReadToEndAsync(ct);
        }

        // BOG doesn't use HMAC signatures — pass empty string.
        // Other gateways can still read their header via the signature param.
        var signature = Request.Headers["X-Payment-Signature"].ToString();

        var ok = await _payments.HandleWebhookAsync(payload, signature, ct);
        if (!ok)
        {
            _logger.LogWarning("Payment webhook rejected.");
            return BadRequest();
        }

        // BOG iPay requires HTTP 200 to acknowledge receipt.
        return Ok();
    }
}
