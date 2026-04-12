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

    public DateTime? PreferredDate { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Flexible;

    [MaxLength(20)]
    public string? ContactPhone { get; set; }

    public List<string> ImageUrls { get; set; } = [];
}
