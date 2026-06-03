namespace CraftNow.API.Models.Enums;

public enum BidStatus
{
    /// <summary>Craftsman has applied (free). Awaiting the client's review.</summary>
    Pending = 1,
    /// <summary>Craftsman accepted the client's offer — the deal is sealed (coins charged).</summary>
    Accepted = 2,
    /// <summary>Not chosen for this job (client picked someone else, or dismissed).</summary>
    Rejected = 3,
    /// <summary>Client has sent this applicant an offer; awaiting the craftsman's accept/decline.</summary>
    Offered = 4,
    /// <summary>Craftsman declined the client's offer (no coins charged). Client may offer another applicant.</summary>
    Declined = 5
}
