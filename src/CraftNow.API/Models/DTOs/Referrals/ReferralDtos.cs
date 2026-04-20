using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Models.DTOs.Referrals;

public class ReferralCodeDto
{
    public string Code { get; set; } = string.Empty;
    public decimal RewardAmount { get; set; }
    public string Currency { get; set; } = "GEL";
    public ReferralStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RedeemedAt { get; set; }
}

public class RedeemReferralRequest
{
    [Required, MaxLength(32)]
    public string Code { get; set; } = string.Empty;
}
