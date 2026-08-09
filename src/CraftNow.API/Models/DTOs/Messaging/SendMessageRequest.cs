using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;

namespace CraftNow.API.Models.DTOs.Messaging;

public class SendMessageRequest
{
    [Required]
    public Guid RecipientId { get; set; }

    [Required, MaxLength(2000), NoControlCharacters]
    public string Content { get; set; } = string.Empty;
}
