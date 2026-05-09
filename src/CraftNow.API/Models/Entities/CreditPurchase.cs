using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

/// <summary>
/// Ties a credit pack purchase to a BOG iPay checkout.
/// Status transitions: Pending → Paid (on webhook) or Pending → Failed.
/// </summary>
public class CreditPurchase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }
    public CreditPackType Pack { get; set; }
    public int CreditsGranted { get; set; }
    public decimal AmountGel { get; set; }
    public string Currency { get; set; } = "GEL";

    /// <summary>BOG iPay order_id — used to match webhooks.</summary>
    public string? ExternalPaymentId { get; set; }

    public CreditPurchaseStatus Status { get; set; } = CreditPurchaseStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public string? CheckoutUrl { get; set; }

    // Navigation
    public ApplicationUser? Craftsman { get; set; }
}
