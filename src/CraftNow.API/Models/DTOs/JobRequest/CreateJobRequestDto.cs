using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class CreateJobRequestDto
{
    [Required]
    public TradeType TradeType { get; set; }

    [Required, MaxLength(2000), NoControlCharacters]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? SubCategory { get; set; }

    // M1: cap at 999_999 GEL. Same upper bound as HourlyRate's broader ceiling —
    // any realistic marketplace job is under 100k; the extra headroom guards
    // against legitimate edge cases without letting a malicious post inject
    // 10^12 GEL headers into the list view.
    [Range(0, 999_999)]
    public decimal? Budget { get; set; }

    /// <summary>
    /// M13 — same rationale as <see cref="CreateBookingRequest.PreferredDate"/>:
    /// require an offset-aware timestamp so local/UTC ambiguity can't silently
    /// drift a scheduled visit by the Tbilisi timezone offset. Optional here
    /// because jobs can be posted without a specific date.
    /// </summary>
    public DateTimeOffset? PreferredDate { get; set; }

    [MaxLength(500), NoControlCharacters]
    public string? Address { get; set; }

    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Flexible;

    // MaxLength alone let any 20-char string through — see GeorgianPhoneAttribute
    // for why that mattered: this is the number the craftsman pays coins to reach.
    [MaxLength(20), GeorgianPhone]
    public string? ContactPhone { get; set; }

    // M1: cap count + each URL scheme-validated against SafeUrl (http(s) or
    // /uploads/ only — no javascript:/data:).
    [MaxCount(10), SafeUrl]
    public List<string> ImageUrls { get; set; } = [];
}
