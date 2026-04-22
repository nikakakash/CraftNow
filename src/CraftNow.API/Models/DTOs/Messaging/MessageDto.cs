namespace CraftNow.API.Models.DTOs.Messaging;

public class MessageDto
{
    public Guid Id { get; set; }
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    /// <summary>
    /// M11 — true when this was sent by admin via AdminController (e.g. a
    /// verification decision). Frontend renders system messages with distinct
    /// styling and hides the reply input for that conversation.
    /// </summary>
    public bool IsSystem { get; set; }
}
