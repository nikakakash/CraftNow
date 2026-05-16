using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required, MaxLength(512)]
    public string RefreshToken { get; set; } = string.Empty;
}
