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

    /// <summary>
    /// Review counts per star rating, index 0 = 1★ .. index 4 = 5★. Computed server-side
    /// because reviews are paginated — the client sees one page and cannot derive the
    /// full histogram itself.
    /// </summary>
    public int[] RatingBreakdown { get; set; } = new int[5];
    public List<string> PortfolioUrls { get; set; } = [];
    public bool IsVerified { get; set; }

    /// <summary>Years of experience the craftsman declares. Null = not provided.</summary>
    public int? ExperienceYears { get; set; }

    /// <summary>Free-form skill tags (e.g. "tiling", "boiler repair").</summary>
    public List<string> Skills { get; set; } = [];

    /// <summary>
    /// Craftsman's self-declared hourly rate in GEL. Null = not set, and the
    /// UI omits the price chip rather than showing a fabricated default.
    /// </summary>
    public decimal? HourlyRate { get; set; }
    public string? AvailabilitySchedule { get; set; }

    /// <summary>
    /// Craftsman's current map-visibility choice. Exposed (as a string name, not
    /// the numeric enum) so the craftsman's own client can decide whether to
    /// render the "Go online" toggle. Not sensitive — the map endpoint is public
    /// and already reveals who's visible; this just makes the UI consistent.
    /// </summary>
    public string MapPresenceMode { get; set; } = "Off";
}
