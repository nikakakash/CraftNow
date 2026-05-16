using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.JobRequest;

public class CreateBidRequest
{
    // M1: cap at 999_999 GEL. Prevents negative-price and absurd-ceiling bids
    // that would break formatting + accounting downstream.
    [Required, Range(0, 999_999)]
    public decimal Price { get; set; }

    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    public DateTimeOffset? ProposedDate { get; set; }
}
