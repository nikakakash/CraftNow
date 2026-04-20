using System.ComponentModel.DataAnnotations.Schema;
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

    // Forces the user to change password on next login (used for seeded admins).
    public bool MustChangePassword { get; set; } = false;

    // Soft-delete fields. EF query filter in ApplicationDbContext hides deleted rows from normal reads.
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Trades stored as a native Postgres <c>integer[]</c> column. Use this in LINQ queries
    /// so <c>TradeIds.Contains((int)x)</c> compiles to <c>= ANY(...)</c> in SQL.
    /// </summary>
    public List<int> TradeIds { get; set; } = [];

    /// <summary>
    /// Typed accessor over <see cref="TradeIds"/>. Not mapped — only <see cref="TradeIds"/> is persisted.
    /// Assigning replaces the backing array. For mutations, prefer working with <see cref="TradeIds"/>
    /// directly since the getter returns a fresh list each call.
    /// </summary>
    [NotMapped]
    public List<TradeType> Trades
    {
        get => TradeIds.Select(i => (TradeType)i).ToList();
        set => TradeIds = value.Select(t => (int)t).ToList();
    }

    public List<string> PortfolioUrls { get; set; } = [];
    public string? VerificationDocumentUrl { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.None;
    public string? VerificationDeniedReason { get; set; }
    public string? AvailabilityScheduleJson { get; set; }

    /// <summary>
    /// Craftsman service location — used for distance-sorting open jobs. Private:
    /// never returned in public craftsman-profile responses. Set explicitly via
    /// <c>/settings</c> (city dropdown optionally refined by a street address) or
    /// implicitly seeded from <see cref="City"/> on first migration.
    /// </summary>
    public double? ServiceLatitude { get; set; }
    public double? ServiceLongitude { get; set; }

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
