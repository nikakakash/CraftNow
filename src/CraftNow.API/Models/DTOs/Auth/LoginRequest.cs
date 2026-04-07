using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Auth;

public class LoginRequest
{
    [Required]
    public string PhoneOrEmail { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
