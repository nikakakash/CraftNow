namespace CraftNow.API.Models.Enums;

public enum CreditTransactionType
{
    Purchase = 1,
    Unlock = 2,
    AdminGrant = 3,
    AdminDeduct = 4,
    Refund = 5,
    /// <summary>Coins charged when a craftsman accepts a client's offer (seals the deal).</summary>
    OfferAccepted = 6,
    /// <summary>Free starting coins granted to a craftsman on registration.</summary>
    SignupGrant = 7,
    /// <summary>Coins charged when a craftsman accepts a direct booking.</summary>
    BookingAccepted = 8,
}
