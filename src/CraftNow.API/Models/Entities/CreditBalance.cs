using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.Entities;

/// <summary>
/// One row per craftsman — tracks current available credit balance.
/// Lazy-initialized by CreditService on first access.
/// </summary>
public class CreditBalance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }

    /// <summary>
    /// EF concurrency token — prevents double-spend when two concurrent
    /// requests both read the same balance and try to deduct.
    /// </summary>
    [ConcurrencyCheck]
    public int Balance { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? Craftsman { get; set; }
}
