namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// Bank of Georgia iPay gateway. Stub.
///
/// Activate by setting in config:
///   Payments__Provider=BogIPay
///   Payments__BogIPay__ClientId=...
///   Payments__BogIPay__ClientSecret=...
///   Payments__BogIPay__WebhookSecret=...
///
/// Reference: https://api.bog.ge/docs/payments/standard
///
/// To finish:
///   1. Implement OAuth2 client-credentials token flow in a private method.
///   2. <see cref="CreateCheckoutAsync"/>: POST /payments/standard/order with amount/currency/orderId.
///      Return the redirect URL from the response.
///   3. <see cref="RefundAsync"/>: POST /payments/standard/refund/{id} with the amount.
///   4. <see cref="HandleWebhookAsync"/>: verify the HMAC-SHA256 signature against WebhookSecret and parse.
/// </summary>
public sealed class BogIPayGateway : IPaymentGateway
{
    private readonly BogIPayOptions _options;
    private readonly ILogger<BogIPayGateway> _logger;

    public BogIPayGateway(BogIPayOptions options, ILogger<BogIPayGateway> logger)
    {
        _options = options;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
            throw new InvalidOperationException(
                "BogIPay credentials are missing. Set Payments__BogIPay__ClientId and ClientSecret.");
    }

    public string ProviderName => "BogIPay";

    public Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default)
    {
        // TODO(bog): implement per https://api.bog.ge/docs/payments/standard
        _logger.LogError("BogIPayGateway.CreateCheckoutAsync called but not implemented.");
        throw new NotImplementedException("BogIPayGateway is a stub. Implement before enabling.");
    }

    public Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default)
    {
        // TODO(bog): implement refund endpoint call.
        throw new NotImplementedException("BogIPayGateway is a stub. Implement before enabling.");
    }

    public Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        // TODO(bog): verify HMAC-SHA256(WebhookSecret, payload) == signature, then parse the JSON.
        throw new NotImplementedException("BogIPayGateway webhook verification is a stub.");
    }
}

public sealed class BogIPayOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? WebhookSecret { get; set; }
}
