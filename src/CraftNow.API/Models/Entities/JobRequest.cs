using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

public class JobRequest
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public TradeType TradeType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? Budget { get; set; }
    public JobRequestStatus Status { get; set; } = JobRequestStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public ApplicationUser Customer { get; set; } = null!;
    public ICollection<Bid> Bids { get; set; } = [];
    public Review? Review { get; set; }
}
