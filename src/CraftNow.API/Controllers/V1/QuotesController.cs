using System.Security.Claims;
using CraftNow.API.Models.DTOs.Quotes;
using CraftNow.API.Models.Entities;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/quotes")]
public class QuotesController : ControllerBase
{
    private readonly IQuoteService _quotes;
    private readonly IInvoiceService _invoices;

    public QuotesController(IQuoteService quotes, IInvoiceService invoices)
    {
        _quotes = quotes;
        _invoices = invoices;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpPost]
    public async Task<ActionResult<QuoteDto>> Create([FromBody] CreateQuoteRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _quotes.CreateAsync(CurrentUserId, request, ct);
            return Ok(dto);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<QuoteDto>> Get(Guid id, CancellationToken ct)
    {
        try
        {
            var dto = await _quotes.GetAsync(id, CurrentUserId, ct);
            return dto is null ? NotFound() : Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("mine/craftsman")]
    public async Task<ActionResult<List<QuoteDto>>> MineAsCraftsman(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        => Ok(await _quotes.ListForCraftsmanAsync(CurrentUserId, page, pageSize, ct));

    [HttpGet("mine/customer")]
    public async Task<ActionResult<List<QuoteDto>>> MineAsCustomer(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        => Ok(await _quotes.ListForCustomerAsync(CurrentUserId, page, pageSize, ct));

    [HttpPost("{id:guid}/send")]
    public async Task<ActionResult<QuoteDto>> Send(Guid id, CancellationToken ct)
    {
        try
        {
            return Ok(await _quotes.SendAsync(id, CurrentUserId, ct));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost("{id:guid}/accept")]
    public async Task<ActionResult<QuoteDto>> Accept(Guid id, CancellationToken ct)
        => await Transition(id, QuoteStatus.Accepted, ct);

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<QuoteDto>> Reject(Guid id, CancellationToken ct)
        => await Transition(id, QuoteStatus.Rejected, ct);

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> Pdf(Guid id, CancellationToken ct)
    {
        try
        {
            var bytes = await _invoices.RenderQuotePdfAsync(id, CurrentUserId, ct);
            return File(bytes, "application/pdf", $"craftnow-quote-{id:N}.pdf");
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    private async Task<ActionResult<QuoteDto>> Transition(Guid id, QuoteStatus status, CancellationToken ct)
    {
        try
        {
            return Ok(await _quotes.SetStatusAsync(id, CurrentUserId, status, ct));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}
