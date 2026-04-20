using System.Security.Claims;
using CraftNow.API.Models.DTOs.Referrals;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/referrals")]
public class ReferralsController : ControllerBase
{
    private readonly IReferralService _referrals;

    public ReferralsController(IReferralService referrals)
    {
        _referrals = referrals;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpGet("me")]
    public async Task<ActionResult<ReferralCodeDto>> Mine(CancellationToken ct)
        => Ok(await _referrals.GetOrCreateForUserAsync(CurrentUserId, ct));

    [HttpGet("me/redemptions")]
    public async Task<ActionResult<List<ReferralCodeDto>>> MyRedemptions(CancellationToken ct)
        => Ok(await _referrals.GetRedemptionsForOwnerAsync(CurrentUserId, ct));

    [HttpPost("redeem")]
    public async Task<ActionResult> Redeem([FromBody] RedeemReferralRequest request, CancellationToken ct)
    {
        var redeemed = await _referrals.RedeemAsync(CurrentUserId, request.Code, ct);
        if (redeemed is null)
            return BadRequest(new { message = "Invalid, expired, or already-used referral code." });
        return Ok(new { code = redeemed.Code, reward = redeemed.RewardAmount, currency = redeemed.Currency });
    }
}
