namespace CraftNow.API.Models.Entities;

public class Review
{
    public Guid Id { get; set; }
    public Guid ReviewerId { get; set; }
    public Guid CraftsmanId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? JobRequestId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Soft-delete
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public ApplicationUser Reviewer { get; set; } = null!;
    public ApplicationUser Craftsman { get; set; } = null!;
    public Booking? Booking { get; set; }
    public JobRequest? JobRequest { get; set; }
}
