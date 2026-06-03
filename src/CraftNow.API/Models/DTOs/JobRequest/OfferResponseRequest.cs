namespace CraftNow.API.Models.DTOs.JobRequest;

/// <summary>Craftsman's reply to a client's offer. <c>Accept = true</c> charges coins and seals the deal.</summary>
public class OfferResponseRequest
{
    public bool Accept { get; set; }
}
