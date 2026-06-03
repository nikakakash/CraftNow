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

    /// <summary>
    /// Craftsman's self-declared hourly rate in GEL. Null = not set; the
    /// public card omits the price chip rather than falling back to a fake
    /// default. Bounded at [0, 10000] via <c>UpdateProfileRequest</c> validation.
    /// </summary>
    [Column(TypeName = "numeric(8,2)")]
    public decimal? HourlyRate { get; set; }

    public List<string> PortfolioUrls { get; set; } = [];

    /// <summary>Craftsman's self-declared years of experience. Null for customers / not set.</summary>
    public int? ExperienceYears { get; set; }

    /// <summary>
    /// Craftsman's skill tags, stored as a native Postgres <c>text[]</c> column
    /// (same pattern as <see cref="PortfolioUrls"/>). Empty for customers.
    /// </summary>
    public List<string> Skills { get; set; } = [];

    public string? VerificationDocumentUrl { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.None;
    public string? VerificationDeniedReason { get; set; }
    public string? AvailabilityScheduleJson { get; set; }

    /// <summary>
    /// Craftsman home base — used for distance-sorting open jobs (Option C
    /// feature on <c>/jobs</c>) and as the pin coord when <see cref="MapPresenceMode"/>
    /// is <see cref="Enums.MapPresenceMode.Static"/>. Raw value is private; the
    /// public map endpoint jitters it through <c>MapCoordJitter.Round</c>.
    /// </summary>
    public double? ServiceLatitude { get; set; }
    public double? ServiceLongitude { get; set; }

    /// <summary>
    /// Craftsman's choice for map visibility. Default <see cref="Enums.MapPresenceMode.Off"/>
    /// — opt-in required. See <see cref="Enums.MapPresenceMode"/> for semantics.
    /// </summary>
    public MapPresenceMode MapPresenceMode { get; set; } = MapPresenceMode.Off;

    /// <summary>
    /// Live location, set by the browser on "Go online" and refreshed every
    /// ~5 min via <c>POST /api/v1/craftsmen/me/presence</c>. Only used when
    /// <see cref="MapPresenceMode"/> is <see cref="Enums.MapPresenceMode.Live"/>
    /// and <see cref="OnlineUntil"/> is in the future.
    /// </summary>
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }

    /// <summary>
    /// UTC timestamp after which the live presence is considered expired.
    /// Each heartbeat resets this to <c>now + 15 min</c>. Null = craftsman is
    /// offline (or never went online).
    /// </summary>
    public DateTime? OnlineUntil { get; set; }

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
