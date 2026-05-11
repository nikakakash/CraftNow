using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Auth;

public class DeleteAccountRequest
{
    [Required] public string Password { get; set; } = string.Empty;
}
