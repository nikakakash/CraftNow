using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;

namespace CraftNow.API.Models.DTOs.Review;

public class CreateReviewRequest
{
    [Required, Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(2000), NoControlCharacters]
    public string? Comment { get; set; }

    public Guid? BookingId { get; set; }
    public Guid? JobRequestId { get; set; }
}
