namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// Pay-in-person gateway. Active by default and any time the platform has no real payment credentials.
/// <para>
/// Behaviour:
///   CreateCheckoutAsync → returns RequiresAction=false; the UI should show "pay the craftsman directly on completion".
///   RefundAsync          → returns Succeeded=false with a note ("manual cash refund required").
///   HandleWebhookAsync   → returns null (this gateway has no webhooks).
/// </para>
/// </summary>
public sealed class NoOpPaymentGateway : IPaymentGateway
{
    public string ProviderName => "NoOp";

    public Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new PaymentCheckoutResult(
            RequiresAction: false,
            CheckoutUrl: null,
            ProviderTransactionId: $"noop_{bookingId:N}",
            Notes: "No online payment configured. Customer pays the craftsman directly on completion."));
    }

    public Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new PaymentRefundResult(
            Succeeded: false,
            ProviderRefundId: null,
            Notes: $"NoOp gateway cannot issue refunds automatically. Resolve '{reason}' with a manual cash refund."));
    }

    public Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<PaymentWebhookEvent?>(null);
    }
}
