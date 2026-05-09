using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Web;

namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// Bank of Georgia iPay payment gateway.
///
/// Activate by setting in config:
///   Payments__Provider=BogIPay
///   Payments__BogIPay__ClientId=...       (from BOG merchant registration)
///   Payments__BogIPay__ClientSecret=...   (from BOG merchant registration)
///
/// Optional overrides:
///   Payments__BogIPay__BaseUrl=...        (default: https://ipay.ge/opay/api/v1)
///   Payments__BogIPay__RedirectUrl=...    (default: http://localhost:3000/payments/result)
///
/// Reference: https://api.bog.ge/docs/en/ipay/
///
/// Flow:
///   1. OAuth2 client-credentials → Bearer token (cached until near-expiry)
///   2. POST /checkout/orders → redirect customer to approve URL
///   3. Customer pays → BOG POSTs form-urlencoded callback to our webhook
///   4. Webhook verifies payment_hash, returns 200
///   5. Refunds via POST /checkout/refund (form-urlencoded)
/// </summary>
public sealed class BogIPayGateway : IPaymentGateway
{
    private readonly BogIPayOptions _options;
    private readonly HttpClient _http;
    private readonly ILogger<BogIPayGateway> _logger;

    // Token cache
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _cachedToken;
    private DateTime _tokenExpiresAt = DateTime.MinValue;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public BogIPayGateway(BogIPayOptions options, HttpClient http, ILogger<BogIPayGateway> logger)
    {
        _options = options;
        _http = http;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
            throw new InvalidOperationException(
                "BogIPay credentials are missing. Set Payments__BogIPay__ClientId and Payments__BogIPay__ClientSecret.");
    }

    public string ProviderName => "BogIPay";

    // -----------------------------------------------------------------------
    // OAuth2 client-credentials token (cached)
    // -----------------------------------------------------------------------
    private async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        // Fast path — cached token still valid
        if (_cachedToken is not null && DateTime.UtcNow < _tokenExpiresAt)
            return _cachedToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            // Double-check after acquiring lock
            if (_cachedToken is not null && DateTime.UtcNow < _tokenExpiresAt)
                return _cachedToken;

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));

            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"{_options.BaseUrl}/oauth2/token");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            request.Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "client_credentials"),
            });

            var response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            var tokenResponse = JsonSerializer.Deserialize<BogTokenResponse>(json, JsonOpts)
                ?? throw new InvalidOperationException("BOG iPay returned empty token response.");

            _cachedToken = tokenResponse.AccessToken
                ?? throw new InvalidOperationException("BOG iPay token response missing access_token.");

            // Expire 30 seconds early to avoid using a token that's about to die
            var expiresIn = tokenResponse.ExpiresIn > 0 ? tokenResponse.ExpiresIn : 3600;
            _tokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresIn - 30);

            _logger.LogInformation("BOG iPay access token acquired, expires in {ExpiresIn}s", expiresIn);
            return _cachedToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    // -----------------------------------------------------------------------
    // Create checkout order
    // -----------------------------------------------------------------------
    public async Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);

        var body = new BogCheckoutRequest
        {
            Intent = "CAPTURE",
            Items = new[]
            {
                new BogCheckoutItem
                {
                    Amount = amount.ToString("F2"),
                    Description = description,
                    Quantity = 1,
                    ProductId = $"booking-{bookingId}",
                },
            },
            Locale = "ka",
            ShopOrderId = bookingId.ToString(),
            RedirectUrl = _options.RedirectUrl,
            ShowShopOrderIdOnExtract = true,
            CaptureMethod = "AUTOMATIC",
            PurchaseUnits = new[]
            {
                new BogPurchaseUnit
                {
                    Amount = new BogAmount
                    {
                        CurrencyCode = "GEL",
                        Value = amount,
                    },
                },
            },
        };

        var jsonBody = JsonSerializer.Serialize(body, JsonOpts);

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{_options.BaseUrl}/checkout/orders");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "BOG iPay checkout failed with {StatusCode}: {Body}",
                response.StatusCode, errorBody);
            throw new InvalidOperationException(
                $"BOG iPay checkout request failed: HTTP {(int)response.StatusCode}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var checkoutResponse = JsonSerializer.Deserialize<BogCheckoutResponse>(responseJson, JsonOpts)
            ?? throw new InvalidOperationException("BOG iPay returned empty checkout response.");

        // Find the approve link (where we redirect the customer)
        var approveLink = checkoutResponse.Links?
            .FirstOrDefault(l => string.Equals(l.Rel, "approve", StringComparison.OrdinalIgnoreCase));

        var checkoutUrl = approveLink?.Href
            ?? throw new InvalidOperationException("BOG iPay checkout response missing approve link.");

        _logger.LogInformation(
            "BOG iPay checkout created: OrderId={OrderId}, BookingId={BookingId}",
            checkoutResponse.OrderId, bookingId);

        // Store payment_hash in Notes for webhook verification later
        return new PaymentCheckoutResult(
            RequiresAction: true,
            CheckoutUrl: checkoutUrl,
            ProviderTransactionId: checkoutResponse.OrderId,
            Notes: checkoutResponse.PaymentHash ?? "");
    }

    // -----------------------------------------------------------------------
    // Refund (full or partial)
    // -----------------------------------------------------------------------
    public async Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);

        // BOG refund uses a different path: /opay/api/v1/checkout/refund
        // and form-urlencoded body
        var formFields = new List<KeyValuePair<string, string>>
        {
            new("order_id", providerTransactionId),
        };

        // Include amount for partial refund. BOG: omit amount for full refund.
        if (amount > 0)
            formFields.Add(new("amount", amount.ToString("F2")));

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{_options.BaseUrl}/checkout/refund");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new FormUrlEncodedContent(formFields);

        var response = await _http.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "BOG iPay refund failed for order {OrderId}: {StatusCode} {Body}",
                providerTransactionId, response.StatusCode, responseBody);

            return new PaymentRefundResult(
                Succeeded: false,
                ProviderRefundId: null,
                Notes: $"Refund failed: HTTP {(int)response.StatusCode}");
        }

        _logger.LogInformation(
            "BOG iPay refund succeeded for order {OrderId}, amount={Amount}",
            providerTransactionId, amount);

        return new PaymentRefundResult(
            Succeeded: true,
            ProviderRefundId: providerTransactionId,
            Notes: $"Refund processed via BOG iPay. Reason: {reason}");
    }

    // -----------------------------------------------------------------------
    // Webhook: parse form-urlencoded callback from BOG
    // -----------------------------------------------------------------------
    public Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        // BOG sends application/x-www-form-urlencoded — the controller serializes
        // the form fields as "key=value&key=value" in the payload string.
        if (string.IsNullOrWhiteSpace(payload))
        {
            _logger.LogWarning("BOG iPay webhook received empty payload.");
            return Task.FromResult<PaymentWebhookEvent?>(null);
        }

        var fields = HttpUtility.ParseQueryString(payload);

        var status = fields["status"];
        var orderId = fields["order_id"];
        var paymentHash = fields["payment_hash"];
        var shopOrderId = fields["shop_order_id"];
        var ipayPaymentId = fields["ipay_payment_id"];
        var statusDescription = fields["status_description"];
        var paymentMethod = fields["payment_method"];
        var cardType = fields["card_type"];
        var pan = fields["pan"];
        var transactionId = fields["transaction_id"];

        if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(status))
        {
            _logger.LogWarning("BOG iPay webhook missing required fields (order_id or status).");
            return Task.FromResult<PaymentWebhookEvent?>(null);
        }

        // BOG does not sign callbacks with HMAC. Verification relies on:
        // 1. The payment_hash matching what was returned at checkout creation
        //    (checked downstream by PaymentsService when it looks up the payment by ExternalId)
        // 2. The callback URL being registered with BOG and not publicly known
        if (string.IsNullOrWhiteSpace(paymentHash))
        {
            _logger.LogWarning("BOG iPay webhook missing payment_hash for order {OrderId}.", orderId);
        }

        _logger.LogInformation(
            "BOG iPay webhook received: OrderId={OrderId}, Status={Status}, Method={Method}, Card={Card}",
            orderId, status, paymentMethod, cardType);

        var metadata = new Dictionary<string, string>
        {
            ["payment_hash"] = paymentHash ?? "",
            ["shop_order_id"] = shopOrderId ?? "",
            ["ipay_payment_id"] = ipayPaymentId ?? "",
            ["status_description"] = statusDescription ?? "",
            ["payment_method"] = paymentMethod ?? "",
            ["card_type"] = cardType ?? "",
            ["pan"] = pan ?? "",
            ["transaction_id"] = transactionId ?? "",
        };

        var evt = new PaymentWebhookEvent(
            Type: "payment",
            ProviderTransactionId: orderId,
            Amount: 0, // BOG callback doesn't include the amount
            Status: status, // "success" or "error" — mapped by PaymentsService
            Metadata: metadata);

        return Task.FromResult<PaymentWebhookEvent?>(evt);
    }
}

// ---------------------------------------------------------------------------
// Options
// ---------------------------------------------------------------------------
public sealed class BogIPayOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string BaseUrl { get; set; } = "https://ipay.ge/opay/api/v1";
    public string RedirectUrl { get; set; } = "http://localhost:3000/payments/result";
}

// ---------------------------------------------------------------------------
// BOG API request/response DTOs (internal, not exposed)
// ---------------------------------------------------------------------------
internal sealed class BogTokenResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
}

internal sealed class BogCheckoutRequest
{
    public string Intent { get; set; } = "CAPTURE";
    public BogCheckoutItem[] Items { get; set; } = [];
    public string Locale { get; set; } = "ka";
    public string? ShopOrderId { get; set; }
    public string? RedirectUrl { get; set; }
    public bool ShowShopOrderIdOnExtract { get; set; } = true;
    public string CaptureMethod { get; set; } = "AUTOMATIC";
    public BogPurchaseUnit[] PurchaseUnits { get; set; } = [];
}

internal sealed class BogCheckoutItem
{
    public string Amount { get; set; } = "0.00";
    public string Description { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public string? ProductId { get; set; }
}

internal sealed class BogPurchaseUnit
{
    public BogAmount Amount { get; set; } = new();
}

internal sealed class BogAmount
{
    public string CurrencyCode { get; set; } = "GEL";
    public decimal Value { get; set; }
}

internal sealed class BogCheckoutResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("payment_hash")]
    public string? PaymentHash { get; set; }

    [JsonPropertyName("order_id")]
    public string? OrderId { get; set; }

    [JsonPropertyName("links")]
    public BogLink[]? Links { get; set; }
}

internal sealed class BogLink
{
    [JsonPropertyName("href")]
    public string? Href { get; set; }

    [JsonPropertyName("rel")]
    public string? Rel { get; set; }

    [JsonPropertyName("method")]
    public string? Method { get; set; }
}
