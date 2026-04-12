using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class CreateBidRequest
{
    [Required]
    public decimal Price { get; set; }

    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    public DateTime? ProposedDate { get; set; }
}
