using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class JobRequestDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public TradeType TradeType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public decimal? Budget { get; set; }
    public JobRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PreferredDate { get; set; }
    public string? Address { get; set; }
    public UrgencyLevel Urgency { get; set; }
    public string? ContactPhone { get; set; }
    public List<string> ImageUrls { get; set; } = [];
    public int BidCount { get; set; }
    public List<BidDto> Bids { get; set; } = [];

    // Geocoded from Address at submission time. Both null when the address couldn't
    // be resolved (uncommon) — the UI should hide any distance indicator in that case.
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    /// <summary>
    /// Distance in km from the *viewing craftsman's* service location to this job.
    /// Populated server-side only when the viewer is authenticated, has a service
    /// location set, and the job was successfully geocoded. Anonymous and customer
    /// viewers receive <c>null</c>.
    /// </summary>
    public double? DistanceKm { get; set; }

    /// <summary>
    /// Whether the viewing craftsman has unlocked this job (paid credits).
    /// Always true for the job owner and admins.
    /// </summary>
    public bool IsUnlocked { get; set; } = true;

    /// <summary>
    /// Number of credits required to unlock this job. 0 if already unlocked.
    /// </summary>
    public int CreditsToUnlock { get; set; } = 0;
}

public class BidDto
{
    public Guid Id { get; set; }
    public Guid CraftsmanId { get; set; }
    public string CraftsmanName { get; set; } = string.Empty;
    public string CraftsmanPhone { get; set; } = string.Empty;
    public string CraftsmanWhatsApp { get; set; } = string.Empty;
    public double CraftsmanRating { get; set; }
    public decimal Price { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime? ProposedDate { get; set; }
    public BidStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
