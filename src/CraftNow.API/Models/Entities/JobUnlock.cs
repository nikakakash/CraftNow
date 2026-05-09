namespace CraftNow.API.Models.Entities;

/// <summary>
/// Records that a craftsman has unlocked (paid credits for) a specific job request.
/// Unique composite (CraftsmanId, JobRequestId) prevents double-charging.
/// </summary>
public class JobUnlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }
    public Guid JobRequestId { get; set; }
    public int CreditsSpent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? Craftsman { get; set; }
    public JobRequest? JobRequest { get; set; }
}
