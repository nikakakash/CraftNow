using CraftNow.API.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.Entities;

public class JobRequest
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public TradeType TradeType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public decimal? Budget { get; set; }
    public JobRequestStatus Status { get; set; } = JobRequestStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PreferredDate { get; set; }
    public string? Address { get; set; }
    public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Flexible;
    public string? ContactPhone { get; set; }
    public List<string> ImageUrls { get; set; } = [];

    // Geocoded from Address at submission time. Null when Address is absent or
    // the geocode failed. Never re-computed (the address a job was posted with
    // is immutable by design — customers re-post rather than edit).
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Soft-delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public ApplicationUser Customer { get; set; } = null!;
    public ICollection<Bid> Bids { get; set; } = [];
    public Review? Review { get; set; }
}
