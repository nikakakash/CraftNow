using System.ComponentModel.DataAnnotations;
using CraftNow.API.Infrastructure.Validation;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Auth;

public class RegisterRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    // Required at the DTO — every downstream email flow (password reset,
    // booking/verification notifications, marketing) silently no-ops for users
    // without an email, so new signups must supply one. Existing users with
    // null Email are gated by the frontend into an email-capture modal before
    // they can use the app.
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    // Craftsman-only fields
    public List<TradeType>? Trades { get; set; }
    // M1: bio capped at 1000 chars to match UpdateProfileRequest.Bio. An
    // unbounded blob here was the same DOS risk it was there.
    [MaxLength(1000)] public string? Bio { get; set; }

    [MaxLength(100)] public string? City { get; set; }
    [MaxLength(500), SafeUrl] public string? ProfilePhotoUrl { get; set; }
    [Range(0, 70)] public int? ExperienceYears { get; set; }
    /// <summary>Up to 20 short skill tags, 50 chars each. Extra entries are ignored server-side.</summary>
    [MaxCount(20), MaxElementLength(50)] public List<string>? Skills { get; set; }
    /// <summary>Past work photos uploaded during registration. Capped at 20 server-side.</summary>
    [MaxCount(20), SafeUrl] public List<string>? PortfolioUrls { get; set; }
}
