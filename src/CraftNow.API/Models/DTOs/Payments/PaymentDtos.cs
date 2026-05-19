using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Models.DTOs.Payments;

public class PaymentDto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "GEL";
    public string Provider { get; set; } = "NoOp";
    public string? ExternalId { get; set; }
    public string? CheckoutUrl { get; set; }
    public PaymentStatus Status { get; set; }
    public string StatusText => Status.ToString();
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? RefundedAt { get; set; }
}

public class CreatePaymentRequest
{
    [Required]
    public Guid BookingId { get; set; }

    [Required, Range(0.01, 100000)]
    public decimal Amount { get; set; }

    public string Currency { get; set; } = "GEL";
}

public class RefundRequestDto
{
    [Required]
    public Guid PaymentId { get; set; }

    [Required, Range(0.01, 100000)]
    public decimal Amount { get; set; }

    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
