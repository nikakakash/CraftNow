using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Credits;

public class AdminDeductCreditsRequest
{
    [Required]
    public Guid CraftsmanId { get; set; }

    [Required]
    [Range(1, 1000)]
    public int Credits { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}
