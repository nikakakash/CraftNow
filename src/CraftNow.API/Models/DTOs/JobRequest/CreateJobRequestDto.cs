using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class CreateJobRequestDto
{
    [Required]
    public TradeType TradeType { get; set; }

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? SubCategory { get; set; }

    public decimal? Budget { get; set; }

    /// <summary>
    /// M13 — same rationale as <see cref="CreateBookingRequest.PreferredDate"/>:
    /// require an offset-aware timestamp so local/UTC ambiguity can't silently
    /// drift a scheduled visit by the Tbilisi timezone offset. Optional here
    /// because jobs can be posted without a specific date.
    /// </summary>
    public DateTimeOffset? PreferredDate { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Flexible;

    [MaxLength(20)]
    public string? ContactPhone { get; set; }

    public List<string> ImageUrls { get; set; } = [];
}
