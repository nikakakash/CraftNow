using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.Entities;

public class Booking
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CraftsmanId { get; set; }
    public TradeType TradeType { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime PreferredDate { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Address { get; set; }
    public string? ContactPhone { get; set; }
    public List<string> ImageUrls { get; set; } = [];
    public DateTime? UpdatedAt { get; set; }

    // Soft-delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Concurrency token — mapped to Postgres system column `xmin`.
    // Prevents two writers racing to update the same row.
    public uint RowVersion { get; set; }

    // Navigation
    public ApplicationUser Customer { get; set; } = null!;
    public ApplicationUser Craftsman { get; set; } = null!;
    public Review? Review { get; set; }
}
