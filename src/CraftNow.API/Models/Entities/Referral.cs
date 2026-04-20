namespace CraftNow.API.Models.Entities;

public enum ReferralStatus { Active = 1, Redeemed = 2, Expired = 3 }

/// <summary>
/// Referral code owned by a user. When redeemed by a new user during their
/// first completed booking, both sides get a credit balance rewarded.
/// Credit is tracked on <see cref="ApplicationUser"/> — not implemented
/// here yet; for now the entity just records redemptions.
/// </summary>
public class Referral
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OwnerId { get; set; }
    public ApplicationUser? Owner { get; set; }

    public string Code { get; set; } = string.Empty;

    public Guid? RedeemedById { get; set; }
    public ApplicationUser? RedeemedBy { get; set; }

    public decimal RewardAmount { get; set; } = 10m;
    public string Currency { get; set; } = "GEL";

    public ReferralStatus Status { get; set; } = ReferralStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RedeemedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
