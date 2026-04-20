using CraftNow.API.Models.DTOs.Referrals;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public interface IReferralService
{
    /// <summary>
    /// Returns the caller's personal referral code, creating one on first access.
    /// </summary>
    Task<ReferralCodeDto> GetOrCreateForUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Redeem a referral code when the current user completes their first booking.
    /// Idempotent: silently succeeds if the user has already redeemed one.
    /// </summary>
    Task<Referral?> RedeemAsync(Guid redeemerId, string code, CancellationToken ct = default);

    Task<List<ReferralCodeDto>> GetRedemptionsForOwnerAsync(Guid ownerId, CancellationToken ct = default);
}
