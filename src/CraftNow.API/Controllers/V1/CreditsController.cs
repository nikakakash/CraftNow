using System.Security.Claims;
using CraftNow.API.Models.DTOs.Credits;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/credits")]
public class CreditsController : ControllerBase
{
    private readonly ICreditService _credits;
    private readonly ILogger<CreditsController> _logger;

    public CreditsController(ICreditService credits, ILogger<CreditsController> logger)
    {
        _credits = credits;
        _logger = logger;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    /// <summary>List available credit packs with pricing.</summary>
    [HttpGet("packs")]
    public ActionResult<List<CreditPackInfoDto>> GetPacks()
    {
        return Ok(_credits.GetAvailablePacks());
    }

    /// <summary>Get current credit balance for the authenticated craftsman.</summary>
    [HttpGet("balance")]
    [Authorize]
    public async Task<ActionResult<CreditBalanceDto>> GetBalance(CancellationToken ct)
    {
        var balance = await _credits.GetBalanceAsync(CurrentUserId, ct);
        return Ok(balance);
    }

    /// <summary>Get credit transaction history (paged).</summary>
    [HttpGet("transactions")]
    [Authorize]
    public async Task<ActionResult<List<CreditTransactionDto>>> GetTransactions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var transactions = await _credits.GetTransactionsAsync(CurrentUserId, page, pageSize, ct);
        return Ok(transactions);
    }

    /// <summary>Purchase a credit pack — returns BOG checkout URL.</summary>
    [HttpPost("purchase")]
    [Authorize]
    public async Task<ActionResult<PurchaseCreditsResponse>> Purchase(
        [FromBody] PurchaseCreditsRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _credits.PurchaseCreditsAsync(CurrentUserId, request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Reconcile a credit purchase against the gateway on return from checkout.
    /// Credits coins if the payment is confirmed. Idempotent and safe to call repeatedly.
    /// </summary>
    [HttpPost("purchase/{id:guid}/reconcile")]
    [Authorize]
    public async Task<ActionResult<ReconcilePurchaseResponse>> Reconcile(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _credits.ReconcilePurchaseAsync(CurrentUserId, id, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    // Note: jobs are no longer "unlocked" by spending coins up-front. In the offer
    // model, applying is free and coins are charged when a craftsman accepts a
    // client's offer (see JobRequestsController .../respond). The legacy unlock
    // endpoint has been removed.
}
