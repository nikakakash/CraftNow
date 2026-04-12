using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Messaging;

public class SendMessageRequest
{
    [Required]
    public Guid RecipientId { get; set; }

    [Required, MaxLength(2000)]
    public string Content { get; set; } = string.Empty;
}
