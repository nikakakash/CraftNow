namespace CraftNow.API.Models.DTOs.Credits;

/// <summary>
/// Result of reconciling a credit purchase against the payment provider on return.
/// <c>Status</c> is "paid", "pending", or "failed".
/// </summary>
public class ReconcilePurchaseResponse
{
    public Guid PurchaseId { get; set; }
    public string Status { get; set; } = "pending";
    public int Balance { get; set; }
    public int CreditsGranted { get; set; }
}
