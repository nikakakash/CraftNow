using System.ComponentModel.DataAnnotations;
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

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    // Craftsman-only fields
    public List<TradeType>? Trades { get; set; }
    public string? Bio { get; set; }
}
