namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// TBC Pay gateway. Stub.
///
/// Activate by setting in config:
///   Payments__Provider=TbcPay
///   Payments__TbcPay__ApiKey=...
///   Payments__TbcPay__WebhookSecret=...
///
/// Reference: https://developers.tbcbank.ge/docs/checkout-overview
///
/// To finish:
///   1. <see cref="CreateCheckoutAsync"/>: POST /v1/tpay/payments with amount/currency/returnUrl.
///   2. <see cref="RefundAsync"/>: POST /v1/tpay/payments/{paymentId}/execution-cancel for refunds.
///   3. <see cref="HandleWebhookAsync"/>: verify signature header per TBC docs and parse payload.
/// </summary>
public sealed class TbcPayGateway : IPaymentGateway
{
    private readonly TbcPayOptions _options;
    private readonly ILogger<TbcPayGateway> _logger;

    public TbcPayGateway(TbcPayOptions options, ILogger<TbcPayGateway> logger)
    {
        _options = options;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException(
                "TbcPay ApiKey is missing. Set Payments__TbcPay__ApiKey.");
    }

    public string ProviderName => "TbcPay";

    public Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default)
    {
        // TODO(tbc): implement per https://developers.tbcbank.ge/docs/checkout-overview
        _logger.LogError("TbcPayGateway.CreateCheckoutAsync called but not implemented.");
        throw new NotImplementedException("TbcPayGateway is a stub. Implement before enabling.");
    }

    public Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("TbcPayGateway is a stub. Implement before enabling.");
    }

    public Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("TbcPayGateway webhook verification is a stub.");
    }
}

public sealed class TbcPayOptions
{
    public string? ApiKey { get; set; }
    public string? WebhookSecret { get; set; }
}
