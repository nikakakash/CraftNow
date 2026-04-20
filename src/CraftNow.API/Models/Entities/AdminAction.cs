namespace CraftNow.API.Models.Entities;

/// <summary>
/// Append-only audit trail of privileged admin actions. Anything an admin does that changes
/// another user's state (ban, verify, delete, role change, force-status, review/job removal)
/// must leave a row here so we can answer "who did what, when, from where".
/// </summary>
public class AdminAction
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AdminId { get; set; }
    public string AdminEmail { get; set; } = string.Empty;

    /// <summary>e.g. "user.ban", "user.unban", "user.delete", "verification.approve".</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Domain entity type: "User" | "Booking" | "JobRequest" | "Review".</summary>
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }

    /// <summary>Optional human-readable notes or JSON blob with before/after values.</summary>
    public string? Details { get; set; }

    public string? Ip { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
