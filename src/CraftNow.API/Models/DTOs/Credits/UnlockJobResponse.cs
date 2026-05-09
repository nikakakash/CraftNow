using CraftNow.API.Models.DTOs.JobRequest;

namespace CraftNow.API.Models.DTOs.Credits;

public class UnlockJobResponse
{
    public bool AlreadyUnlocked { get; set; }
    public int CreditsSpent { get; set; }
    public int RemainingBalance { get; set; }
    public JobRequestDto? Job { get; set; }
}
