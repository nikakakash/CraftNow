using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Craftsman;

public class CraftsmanProfileDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string WhatsAppLink { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public List<TradeType> Trades { get; set; } = [];
    public string? Bio { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public bool IsAvailable { get; set; }
    public string? AvailabilityNote { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public List<string> PortfolioUrls { get; set; } = [];
    public bool IsVerified { get; set; }
    public string? AvailabilitySchedule { get; set; }
}
