using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class CreateJobRequestDto
{
    [Required]
    public TradeType TradeType { get; set; }

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public decimal? Budget { get; set; }
}
