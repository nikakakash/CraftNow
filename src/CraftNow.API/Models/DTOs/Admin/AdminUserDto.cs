namespace CraftNow.API.Models.DTOs.Admin;

public class AdminUserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public List<int> Trades { get; set; } = [];
    public bool IsAvailable { get; set; }
    public bool IsBanned { get; set; }
    public bool IsVerified { get; set; }
    public string? ProfilePhotoUrl { get; set; }
    public string? Bio { get; set; }
    public DateTime CreatedAt { get; set; }
    public int BookingsCount { get; set; }
    public int JobsCount { get; set; }
    public int ReviewsCount { get; set; }
    public string? VerificationDocumentUrl { get; set; }
    public string VerificationStatus { get; set; } = "None";
    public string? VerificationDeniedReason { get; set; }
    public List<string> PortfolioUrls { get; set; } = [];
}
