using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Admin;

public class VerifyDecisionRequest
{
    public bool Approved { get; set; }

    [MaxLength(1000)]
    public string? Reason { get; set; }
}
