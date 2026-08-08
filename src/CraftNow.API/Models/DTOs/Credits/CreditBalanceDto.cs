namespace CraftNow.API.Models.DTOs.Credits;

public class CreditBalanceDto
{
    public int Balance { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>When true, all jobs are free — credit UI should be hidden.</summary>
    public bool FreeStage { get; set; }
    /// <summary>
    /// Coins charged for a base-tier accept: any direct booking, or a job under ₾100.
    /// The cost of accepting a *specific* job offer is value-scaled and arrives on
    /// <c>JobRequestDto.AcceptCost</c> — use that for per-job display and affordability checks.
    /// </summary>
    public int BaseAcceptCost { get; set; }

    /// <summary>Coins charged at the top budget tier, so the UI can render a "X–Y coins" range.</summary>
    public int MaxAcceptCost { get; set; }
}
