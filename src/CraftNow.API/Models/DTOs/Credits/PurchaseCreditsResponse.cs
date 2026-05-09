namespace CraftNow.API.Models.DTOs.Credits;

public class PurchaseCreditsResponse
{
    public Guid PurchaseId { get; set; }
    public string? CheckoutUrl { get; set; }
    public bool RequiresPayment { get; set; }
}
