using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Booking;

public class CreateBookingRequest
{
    [Required]
    public Guid CraftsmanId { get; set; }

    [Required]
    public TradeType TradeType { get; set; }

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime PreferredDate { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [Phone]
    public string? ContactPhone { get; set; }

    public List<string>? ImageUrls { get; set; }
}
