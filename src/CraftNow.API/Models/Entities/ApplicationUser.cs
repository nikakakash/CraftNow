using Microsoft.AspNetCore.Identity;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string City { get; set; } = "თბილისი";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Craftsman-specific fields (null for customers)
    public string? Bio { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public bool IsAvailable { get; set; } = true;
    public string? AvailabilityNote { get; set; }
    public bool IsBanned { get; set; } = false;
    public bool IsVerified { get; set; } = false;
    public List<TradeType> Trades { get; set; } = [];
    public List<string> PortfolioUrls { get; set; } = [];
    public string? VerificationDocumentUrl { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.None;
    public string? VerificationDeniedReason { get; set; }
    public string? AvailabilityScheduleJson { get; set; }

    // Navigation properties
    public ICollection<Booking> CustomerBookings { get; set; } = [];
    public ICollection<Booking> CraftsmanBookings { get; set; } = [];
    public ICollection<JobRequest> JobRequests { get; set; } = [];
    public ICollection<Bid> Bids { get; set; } = [];
    public ICollection<Review> ReviewsGiven { get; set; } = [];
    public ICollection<Review> ReviewsReceived { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}";

    public string WhatsAppLink =>
        !string.IsNullOrEmpty(PhoneNumber)
            ? $"https://wa.me/{PhoneNumber.Replace("+", "").Replace(" ", "")}"
            : string.Empty;
}
