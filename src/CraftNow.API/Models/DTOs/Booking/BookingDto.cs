using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Booking;

public class BookingDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerWhatsApp { get; set; } = string.Empty;
    public Guid CraftsmanId { get; set; }
    public string CraftsmanName { get; set; } = string.Empty;
    public string CraftsmanPhone { get; set; } = string.Empty;
    public string CraftsmanWhatsApp { get; set; } = string.Empty;
    public TradeType TradeType { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime PreferredDate { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Address { get; set; }
    public string? ContactPhone { get; set; }
    public List<string> ImageUrls { get; set; } = [];
}
