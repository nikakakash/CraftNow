using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.Entities;

public enum PaymentStatus
{
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Refunded = 4,
    Cancelled = 5,
    /// <summary>Selected by the NoOpPaymentGateway when no real provider is active.</summary>
    PayInPerson = 10
}

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BookingId { get; set; }
    public Booking? Booking { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "GEL";

    /// <summary>Name of the concrete IPaymentGateway that minted this row (NoOp / BogIPay / TbcPay).</summary>
    public string Provider { get; set; } = "NoOp";

    /// <summary>Provider-side id returned by CreateCheckoutAsync.</summary>
    public string? ExternalId { get; set; }

    public string? CheckoutUrl { get; set; }

    /// <summary>Optimistic concurrency guard — prevents duplicate webhook processing.</summary>
    [ConcurrencyCheck]
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public DateTime? RefundedAt { get; set; }
}

public enum PayoutStatus { Pending = 1, Approved = 2, Paid = 3, Rejected = 4 }

public class PayoutRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CraftsmanId { get; set; }
    public ApplicationUser? Craftsman { get; set; }

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "GEL";

    /// <summary>Masked IBAN / bank account reference — never store full PAN.</summary>
    public string? BankAccount { get; set; }

    public string? Notes { get; set; }

    public PayoutStatus Status { get; set; } = PayoutStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}

public enum RefundStatus { Pending = 1, Approved = 2, Completed = 3, Rejected = 4 }

public class RefundRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaymentId { get; set; }
    public Payment? Payment { get; set; }

    public decimal Amount { get; set; }
    public string? Reason { get; set; }

    public RefundStatus Status { get; set; } = RefundStatus.Pending;

    /// <summary>Provider-side refund id, if/when the gateway returns one.</summary>
    public string? ExternalId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
