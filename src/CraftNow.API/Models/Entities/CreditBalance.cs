namespace CraftNow.API.Models.Entities;

/// <summary>
/// One row per craftsman — tracks current available credit balance.
/// Lazy-initialized by CreditService on first access.
/// </summary>
public class CreditBalance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }
    public int Balance { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? Craftsman { get; set; }
}
