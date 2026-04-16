using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Auth;

public class UpdateProfileRequest
{
    [MaxLength(100)] public string? FirstName { get; set; }
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(1000)] public string? Bio { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    [MaxLength(500)] public string? ProfilePhotoUrl { get; set; }
    public List<TradeType>? Trades { get; set; }
    [MaxLength(500)] public string? AvailabilityNote { get; set; }
    public List<string>? PortfolioUrls { get; set; }
    [MaxLength(500)] public string? VerificationDocumentUrl { get; set; }
    [MaxLength(2000)] public string? AvailabilitySchedule { get; set; }
}
