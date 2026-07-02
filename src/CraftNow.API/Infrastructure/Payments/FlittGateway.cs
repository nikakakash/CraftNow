using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CraftNow.API.Infrastructure.Payments;

/// <summary>
/// Flitt payment gateway (TBC's provider — docs.flitt.com). Hosted-redirect checkout.
///
/// Activate by setting:
///   Payments__Provider=Flitt
///   Payments__Flitt__MerchantId=...        (may live in appsettings.json)
///   Payments__Flitt__PaymentKey=...         (SECRET — user-secrets / env only)
///
/// Flow:
///   CreateCheckoutAsync → POST /api/checkout/url, body {"request":{...}}, returns response.checkout_url.
///   Server callback     → JSON/form posted to server_callback_url, signature verified against the body.
///   GetStatusAsync      → POST /api/status/order_id for reconcile-on-return.
///
/// Signature: sha1( payment_key + "|" + <non-empty param VALUES, keys sorted A→Z, joined "|"> ),
/// lowercase hex, UTF-8. "signature" and "response_signature_string" are excluded from the calc.
/// Amounts are sent/received in minor units (tetri): 20.00 GEL → 2000.
/// </summary>
public sealed class FlittGateway : IPaymentGateway
{
    private const string CheckoutPath = "/api/checkout/url";
    private const string StatusPath = "/api/status/order_id";
    private const string Version = "1.0.1";

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly FlittOptions _options;
    private readonly ILogger<FlittGateway> _logger;

    public FlittGateway(HttpClient http, FlittOptions options, ILogger<FlittGateway> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.MerchantId))
            throw new InvalidOperationException("Flitt MerchantId is missing. Set Payments__Flitt__MerchantId.");
        if (string.IsNullOrWhiteSpace(_options.PaymentKey))
            throw new InvalidOperationException("Flitt PaymentKey is missing. Set Payments__Flitt__PaymentKey (secret).");

        _http.BaseAddress ??= new Uri(string.IsNullOrWhiteSpace(_options.BaseUrl) ? "https://pay.flitt.com" : _options.BaseUrl);
    }

    public string ProviderName => "Flitt";

    // ── Create checkout ──────────────────────────────────────────────────

    public async Task<PaymentCheckoutResult> CreateCheckoutAsync(
        Guid bookingId,
        decimal amount,
        string currency,
        string description,
        CancellationToken cancellationToken = default)
    {
        var orderId = bookingId.ToString();

        var request = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            ["amount"] = ToMinorUnits(amount).ToString(CultureInfo.InvariantCulture),
            ["currency"] = currency,
            ["merchant_id"] = _options.MerchantId,
            ["order_desc"] = description,
            ["order_id"] = orderId,
            ["response_url"] = BuildResponseUrl(orderId),
            ["server_callback_url"] = _options.CallbackUrl,
            ["version"] = Version,
        };
        request["signature"] = Sign(request);

        var root = await PostAsync(CheckoutPath, request, cancellationToken);
        var response = root.GetProperty("response");

        var status = GetString(response, "response_status");
        if (!string.Equals(status, "success", StringComparison.OrdinalIgnoreCase))
        {
            var err = GetString(response, "error_message") ?? GetString(response, "error_code") ?? "unknown";
            _logger.LogError("Flitt checkout failed for order {OrderId}: {Error}", orderId, err);
            throw new InvalidOperationException($"Flitt checkout failed: {err}");
        }

        var checkoutUrl = GetString(response, "checkout_url")
            ?? throw new InvalidOperationException("Flitt checkout response missing checkout_url.");

        _logger.LogInformation("Flitt checkout created for order {OrderId} (payment_id {PaymentId}).",
            orderId, GetString(response, "payment_id"));

        return new PaymentCheckoutResult(
            RequiresAction: true,
            CheckoutUrl: checkoutUrl,
            ProviderTransactionId: orderId,
            Notes: "Flitt hosted checkout");
    }

    // ── Refund (manual for now) ──────────────────────────────────────────

    public Task<PaymentRefundResult> RefundAsync(
        string providerTransactionId,
        decimal amount,
        string reason,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new PaymentRefundResult(
            Succeeded: false,
            ProviderRefundId: null,
            Notes: $"Flitt reversals are not automated. Resolve '{reason}' via a manual reversal in the merchant portal."));

    // ── Server callback ──────────────────────────────────────────────────

    public Task<PaymentWebhookEvent?> HandleWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        var fields = ParsePayload(payload);
        if (fields.Count == 0)
        {
            _logger.LogWarning("Flitt callback: empty/unparseable payload.");
            return Task.FromResult<PaymentWebhookEvent?>(null);
        }

        return Task.FromResult(VerifyAndMap(fields, source: "callback"));
    }

    // ── Status reconcile ─────────────────────────────────────────────────

    public async Task<PaymentWebhookEvent?> GetStatusAsync(
        string providerTransactionId,
        CancellationToken cancellationToken = default)
    {
        var request = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            ["merchant_id"] = _options.MerchantId,
            ["order_id"] = providerTransactionId,
        };
        request["signature"] = Sign(request);

        var root = await PostAsync(StatusPath, request, cancellationToken);
        var response = root.GetProperty("response");

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var prop in response.EnumerateObject())
            fields[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                ? prop.Value.GetString() ?? string.Empty
                : prop.Value.ToString();

        // A status query for an order that never reached payment can come back as
        // response_status=failure with no order_status — treat as "processing", not an error.
        if (!fields.ContainsKey("order_status"))
        {
            _logger.LogInformation("Flitt status for order {OrderId}: no order_status yet.", providerTransactionId);
            return new PaymentWebhookEvent("status", providerTransactionId, 0m, "processing",
                new Dictionary<string, string>());
        }

        return VerifyAndMap(fields, source: "status");
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private PaymentWebhookEvent? VerifyAndMap(IDictionary<string, string> fields, string source)
    {
        var received = fields.TryGetValue("signature", out var sig) ? sig : string.Empty;
        if (!VerifySignature(fields, received))
        {
            _logger.LogWarning("Flitt {Source}: signature mismatch for order {OrderId}.",
                source, fields.TryGetValue("order_id", out var oid) ? oid : "?");
            return null;
        }

        var orderId = fields.TryGetValue("order_id", out var o) ? o : string.Empty;
        var orderStatus = (fields.TryGetValue("order_status", out var os) ? os : string.Empty).ToLowerInvariant();
        var amount = fields.TryGetValue("amount", out var a) && long.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minor)
            ? minor / 100m
            : 0m;

        var normalized = orderStatus switch
        {
            "approved" => "success",
            "declined" or "expired" or "reversed" => "failed",
            _ => "processing", // created, processing, or unknown
        };

        return new PaymentWebhookEvent(
            Type: $"flitt.{source}",
            ProviderTransactionId: orderId,
            Amount: amount,
            Status: normalized,
            Metadata: fields.ToDictionary(kv => kv.Key, kv => kv.Value));
    }

    /// <summary>Signs a request: sha1(payment_key | value1 | value2 | ...) over non-empty values, keys sorted A→Z.</summary>
    private string Sign(IDictionary<string, string?> parameters)
    {
        var values = parameters
            .Where(kv => !string.Equals(kv.Key, "signature", StringComparison.Ordinal))
            .Where(kv => !string.IsNullOrEmpty(kv.Value))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => kv.Value);

        var toHash = _options.PaymentKey + "|" + string.Join("|", values);
        return Sha1Hex(toHash);
    }

    /// <summary>Verifies a response/callback signature (excludes signature + response_signature_string).</summary>
    private bool VerifySignature(IDictionary<string, string> fields, string received)
    {
        if (string.IsNullOrEmpty(received)) return false;

        var values = fields
            .Where(kv => kv.Key is not "signature" and not "response_signature_string")
            .Where(kv => !string.IsNullOrEmpty(kv.Value))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => kv.Value);

        var expected = Sha1Hex(_options.PaymentKey + "|" + string.Join("|", values));
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected),
            Encoding.ASCII.GetBytes(received.ToLowerInvariant()));
    }

    private static string Sha1Hex(string input)
    {
        var bytes = SHA1.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private async Task<JsonElement> PostAsync(string path, IDictionary<string, string?> request, CancellationToken ct)
    {
        var body = new Dictionary<string, object> { ["request"] = request };
        using var content = new StringContent(JsonSerializer.Serialize(body, JsonOpts), Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync(path, content, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        resp.EnsureSuccessStatusCode();
        return JsonDocument.Parse(raw).RootElement.Clone();
    }

    private string BuildResponseUrl(string orderId)
    {
        var baseUrl = _options.ResponseUrl ?? "http://localhost:3000/payments/result";
        var sep = baseUrl.Contains('?') ? '&' : '?';
        return $"{baseUrl}{sep}purchase={Uri.EscapeDataString(orderId)}";
    }

    private static long ToMinorUnits(decimal amount) => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    private static string? GetString(JsonElement el, string name) =>
        el.TryGetProperty(name, out var v)
            ? (v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString())
            : null;

    /// <summary>Parses a callback body that may be JSON (optionally wrapped in "response") or urlencoded form.</summary>
    private static Dictionary<string, string> ParsePayload(string payload)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(payload)) return result;

        var trimmed = payload.TrimStart();
        if (trimmed.StartsWith('{'))
        {
            var root = JsonDocument.Parse(trimmed).RootElement;
            if (root.TryGetProperty("response", out var wrapped) && wrapped.ValueKind == JsonValueKind.Object)
                root = wrapped;
            foreach (var prop in root.EnumerateObject())
                result[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                    ? prop.Value.GetString() ?? string.Empty
                    : prop.Value.ToString();
        }
        else
        {
            foreach (var pair in payload.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = pair.IndexOf('=');
                if (idx <= 0) continue;
                var key = Uri.UnescapeDataString(pair[..idx]);
                var val = Uri.UnescapeDataString(pair[(idx + 1)..]);
                result[key] = val;
            }
        }

        return result;
    }
}

public sealed class FlittOptions
{
    /// <summary>Merchant id assigned by Flitt (numeric, sent as string).</summary>
    public string? MerchantId { get; set; }

    /// <summary>Payment secret key used to sign requests and verify callbacks. SECRET.</summary>
    public string? PaymentKey { get; set; }

    /// <summary>API base, defaults to https://pay.flitt.com.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Frontend page the customer returns to after paying (a ?purchase=... param is appended).</summary>
    public string? ResponseUrl { get; set; }

    /// <summary>Public backend webhook URL for server-to-server callbacks (prod). Empty in dev.</summary>
    public string? CallbackUrl { get; set; }
}
