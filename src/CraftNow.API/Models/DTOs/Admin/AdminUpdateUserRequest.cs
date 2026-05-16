using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Admin;

public class AdminUpdateUserRequest
{
    [Range(0, 2)]
    public int? Role { get; set; }
    public bool? IsBanned { get; set; }
    public bool? IsVerified { get; set; }
}
