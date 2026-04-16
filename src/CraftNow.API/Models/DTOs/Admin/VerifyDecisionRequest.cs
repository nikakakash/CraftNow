namespace CraftNow.API.Models.DTOs.Admin;

public class VerifyDecisionRequest
{
    public bool Approved { get; set; }
    public string? Reason { get; set; }
}
