using CraftNow.API.Models.Entities;

namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// Payment gateway abstraction.
/// Ships with <see cref="NoOpPaymentGateway"/> as the default — bookings are marked pay-in-person.
/// Drop in <see cref="BogIPayGateway"/> or <see cref="TbcPayGateway"/> when credentials are available.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>Name shown in logs and audit trails (e.g. "NoOp", "BogIPay", "TbcPay").</summary>
    string ProviderName { get; }

    /// <summary>
    /// Create a checkout session and return a URL the customer can visit to pay, or a marker
    /// indicating no payment action is required (see <see cref="PaymentCheckoutResult.RequiresAction"/>).
    /// </summary>
    Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Full or partial refund. Partial refunds pass an amount less than the original charge.
    /// </summary>
    Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verify and parse an inbound webhook payload. Returns the decoded event or null if the signature is invalid.
    /// </summary>
    Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Query the provider for the current status of a transaction by its provider transaction id
    /// (for us, the merchant order_id). Used to reconcile a payment when the customer returns to the
    /// site, independently of the server callback (the callback can't reach localhost in dev, and can
    /// be missed in prod). Gateways without a status API return <c>null</c>.
    /// </summary>
    Task<PaymentWebhookEvent?> GetStatusAsync(
        string providerTransactionId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<PaymentWebhookEvent?>(null);
}

public sealed record PaymentCheckoutResult(
    bool RequiresAction,
    string? CheckoutUrl,
    string? ProviderTransactionId,
    string Notes);

public sealed record PaymentRefundResult(
    bool Succeeded,
    string? ProviderRefundId,
    string Notes);

public sealed record PaymentWebhookEvent(
    string Type,
    string ProviderTransactionId,
    decimal Amount,
    string Status,
    IReadOnlyDictionary<string, string> Metadata);
