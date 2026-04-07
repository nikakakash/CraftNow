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

    [EmailAddress]
    public string? Email { get; set; }

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    // Craftsman-only fields
    public List<TradeType>? Trades { get; set; }
    public string? Bio { get; set; }
}
