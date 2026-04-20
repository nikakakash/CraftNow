namespace CraftNow.API.Models.Entities;

/// <summary>
/// In-app notification delivered to a single user. The UI polls
/// <c>/api/v1/notifications</c> and/or receives real-time SignalR pushes on the
/// <c>NotificationReceived</c> hub event.
/// </summary>
public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    /// <summary>
    /// Short stable code used by the UI to pick an icon / translation key.
    /// Examples: <c>booking.created</c>, <c>booking.accepted</c>,
    /// <c>bid.placed</c>, <c>bid.accepted</c>, <c>review.received</c>,
    /// <c>verification.approved</c>, <c>verification.denied</c>,
    /// <c>message.admin</c>.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Localized title rendered in the dropdown.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional body text. Keep it short — long form lives on the target page.</summary>
    public string? Body { get; set; }

    /// <summary>Deep link that clicking the notification should navigate to.</summary>
    public string? Link { get; set; }

    /// <summary>Arbitrary JSON payload for feature-specific metadata.</summary>
    public string? MetadataJson { get; set; }

    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
