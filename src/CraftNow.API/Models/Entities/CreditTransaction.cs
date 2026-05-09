using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

/// <summary>
/// Immutable audit log of every credit change — purchases, unlocks, admin grants/deducts, refunds.
/// </summary>
public class CreditTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }

    /// <summary>Positive = credits added, negative = credits spent.</summary>
    public int Amount { get; set; }

    /// <summary>Balance snapshot after this transaction.</summary>
    public int BalanceAfter { get; set; }

    public CreditTransactionType Type { get; set; }

    /// <summary>
    /// Context-dependent reference:
    /// - Unlock: JobRequestId
    /// - Purchase: CreditPurchaseId
    /// - AdminGrant/AdminDeduct: AdminUserId
    /// </summary>
    public string? ReferenceId { get; set; }

    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? Craftsman { get; set; }
}
