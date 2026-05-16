using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Auth;

public class LoginRequest
{
    [Required, MaxLength(256)]
    public string PhoneOrEmail { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
