using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

public class Bid
{
    public Guid Id { get; set; }
    public Guid JobRequestId { get; set; }
    public Guid CraftsmanId { get; set; }
    public decimal Price { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime? ProposedDate { get; set; }
    public BidStatus Status { get; set; } = BidStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Concurrency token — mapped to Postgres system column `xmin`.
    // Prevents two craftsmen racing to be accepted.
    public uint RowVersion { get; set; }

    // Navigation
    public JobRequest JobRequest { get; set; } = null!;
    public ApplicationUser Craftsman { get; set; } = null!;
}
