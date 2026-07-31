using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Auth;

public class UpdateProfileRequest
{
    [MaxLength(100)] public string? FirstName { get; set; }
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(1000)] public string? Bio { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    // Null = leave alone (most callers). A concrete value sets/changes the
    // user's email — used by the email-capture modal that gates legacy users
    // who registered before email became required.
    [EmailAddress, MaxLength(256)] public string? Email { get; set; }

    /// <summary>
    /// Craftsman's self-declared hourly rate in GEL. Null = leave unchanged.
    /// Range is intentionally permissive on the low end (0 = "ask me / free
    /// estimates") but hard-capped at 10,000 on the high end to reject
    /// accidental or malicious four-plus-digit entries.
    /// </summary>
    [Range(0, 10000)] public decimal? HourlyRate { get; set; }

    /// <summary>
    /// Craftsman's "accepting new work" flag. Null = leave unchanged. `true`
    /// means the craftsman appears with a green "available" dot in search
    /// and can be filtered via the `availableOnly` toggle; `false` means
    /// they remain searchable but visibly unavailable.
    ///
    /// Nothing on the server auto-flips this. It's a manual declaration by
    /// the craftsman (via the settings toggle) — accepting a booking or bid
    /// does not change it, because most trades can have multiple parallel
    /// jobs and still be accepting walk-ins.
    /// </summary>
    public bool? IsAvailable { get; set; }
    // H9 — [SafeUrl] rejects javascript: / data: / protocol-relative / any
    // non-upload relative path. Prevents a craftsman from planting a stored
    // XSS payload in fields that render as <img src> or <a href>.
    [MaxLength(500), SafeUrl] public string? ProfilePhotoUrl { get; set; }
    public List<TradeType>? Trades { get; set; }

    /// <summary>Years of experience. Null = leave unchanged.</summary>
    [Range(0, 70)] public int? ExperienceYears { get; set; }

    /// <summary>Skill tags, 50 chars each. Null = leave unchanged; capped at 20 entries server-side.</summary>
    [MaxCount(20), MaxElementLength(50)] public List<string>? Skills { get; set; }

    [MaxLength(500)] public string? AvailabilityNote { get; set; }
    // M1: cap at 20 portfolio items — a reasonable showroom size and
    // matches the frontend's upload flow (which batches up to 5 per attempt).
    [MaxCount(20), SafeUrl] public List<string>? PortfolioUrls { get; set; }
    [MaxLength(500), SafeUrl] public string? VerificationDocumentUrl { get; set; }
    [MaxLength(2000)] public string? AvailabilitySchedule { get; set; }

    /// <summary>
    /// Free-text location query used to set the craftsman's service coord. Empty
    /// string ("") explicitly clears the existing coord (used when a craftsman wants
    /// to opt out of distance sorting). Null leaves the current coord alone.
    /// Typical values: "Tbilisi", "Vake, Tbilisi", "Chavchavadze 40, Tbilisi".
    /// </summary>
    [MaxLength(300)] public string? ServiceLocationQuery { get; set; }

    /// <summary>
    /// Map visibility choice. Sent as one of "Off" | "Static" | "Live" to match
    /// the backend enum names. Null leaves the current mode alone.
    /// </summary>
    [MaxLength(10)] public string? MapPresenceMode { get; set; }
}
