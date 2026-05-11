namespace CraftNow.API.Models.DTOs.Credits;

public class CreditBalanceDto
{
    public int Balance { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>When true, all jobs are free — credit UI should be hidden.</summary>
    public bool FreeStage { get; set; }
}
