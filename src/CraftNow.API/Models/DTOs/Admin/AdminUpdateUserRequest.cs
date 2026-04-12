namespace CraftNow.API.Models.DTOs.Admin;

public class AdminUpdateUserRequest
{
    public int? Role { get; set; }
    public bool? IsBanned { get; set; }
    public bool? IsVerified { get; set; }
}
