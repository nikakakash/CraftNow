namespace CraftNow.API.Models.Entities;

public class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;

    /// <summary>
    /// M11 — distinguishes admin / platform broadcasts from normal user DMs.
    /// Verification approve/deny messages are sent by the admin account but
    /// must visually render as non-replyable system notices so users don't
    /// mistake them for a personal conversation with an admin.
    /// </summary>
    public bool IsSystem { get; set; } = false;

    public Conversation Conversation { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;
}
