using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CraftNow.API.Infrastructure.Payments;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Protected;

namespace CraftNow.API.Tests.Infrastructure;

public class FlittGatewayTests
{
    private static readonly FlittOptions DefaultOptions = new()
    {
        MerchantId = "1549901",
        PaymentKey = "test",
        BaseUrl = "https://pay.flitt.com",
        ResponseUrl = "http://localhost:3000/payments/result",
        CallbackUrl = "https://api.craftnow.ge/api/v1/payments/webhook",
    };

    private static (FlittGateway gateway, Mock<HttpMessageHandler> handler) CreateGateway(FlittOptions? options = null)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        var httpClient = new HttpClient(handlerMock.Object);
        var gw = new FlittGateway(httpClient, options ?? DefaultOptions, NullLogger<FlittGateway>.Instance);
        return (gw, handlerMock);
    }

    /// <summary>Independent reimplementation of the signature: sha1(secret | v1 | v2 | ...), values pre-sorted by caller.</summary>
    private static string Sign(string secret, params string[] valuesSortedByKey)
    {
        var toHash = secret + "|" + string.Join("|", valuesSortedByKey);
        return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(toHash))).ToLowerInvariant();
    }

    private static void SetupPost(Mock<HttpMessageHandler> handler, string pathContains, string responseJson,
        HttpStatusCode code = HttpStatusCode.OK, Action<string>? captureBody = null)
    {
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r => r.RequestUri!.AbsolutePath.Contains(pathContains)),
                ItExpr.IsAny<CancellationToken>())
            .Returns(async (HttpRequestMessage req, CancellationToken _) =>
            {
                if (captureBody is not null && req.Content is not null)
                    captureBody(await req.Content.ReadAsStringAsync());
                return new HttpResponseMessage(code) { Content = new StringContent(responseJson) };
            });
    }

    // ── Constructor ──────────────────────────────────────────────────────

    [Fact]
    public void Constructor_MissingMerchantId_Throws()
    {
        var opts = new FlittOptions { MerchantId = "", PaymentKey = "x" };
        var act = () => CreateGateway(opts);
        act.Should().Throw<InvalidOperationException>().WithMessage("*MerchantId*");
    }

    [Fact]
    public void Constructor_MissingPaymentKey_Throws()
    {
        var opts = new FlittOptions { MerchantId = "1549901", PaymentKey = "" };
        var act = () => CreateGateway(opts);
        act.Should().Throw<InvalidOperationException>().WithMessage("*PaymentKey*");
    }

    [Fact]
    public void ProviderName_ReturnsFlitt()
    {
        var (gw, _) = CreateGateway();
        gw.ProviderName.Should().Be("Flitt");
    }

    // ── CreateCheckoutAsync ──────────────────────────────────────────────

    [Fact]
    public async Task CreateCheckoutAsync_SendsAmountInTetri_AndWrapsInRequest()
    {
        var (gw, handler) = CreateGateway();
        string? sentBody = null;
        SetupPost(handler, "/api/checkout/url",
            """{"response":{"response_status":"success","checkout_url":"https://pay.flitt.com/checkout/abc","payment_id":"805230052"}}""",
            captureBody: b => sentBody = b);

        var bookingId = Guid.NewGuid();
        var result = await gw.CreateCheckoutAsync(bookingId, 20.00m, "GEL", "Starter pack");

        result.RequiresAction.Should().BeTrue();
        result.CheckoutUrl.Should().Be("https://pay.flitt.com/checkout/abc");
        result.ProviderTransactionId.Should().Be(bookingId.ToString());

        sentBody.Should().NotBeNull();
        using var doc = JsonDocument.Parse(sentBody!);
        var request = doc.RootElement.GetProperty("request");
        request.GetProperty("amount").GetString().Should().Be("2000"); // 20.00 GEL → tetri
        request.GetProperty("currency").GetString().Should().Be("GEL");
        request.GetProperty("order_id").GetString().Should().Be(bookingId.ToString());
        request.GetProperty("signature").GetString().Should().NotBeNullOrEmpty();
        request.GetProperty("response_url").GetString().Should().Contain($"purchase={bookingId}");
    }

    [Fact]
    public async Task CreateCheckoutAsync_NonRoundAmount_RoundsToTetri()
    {
        var (gw, handler) = CreateGateway();
        string? sentBody = null;
        SetupPost(handler, "/api/checkout/url",
            """{"response":{"response_status":"success","checkout_url":"https://pay.flitt.com/c/1"}}""",
            captureBody: b => sentBody = b);

        await gw.CreateCheckoutAsync(Guid.NewGuid(), 55.55m, "GEL", "Standard");

        using var doc = JsonDocument.Parse(sentBody!);
        doc.RootElement.GetProperty("request").GetProperty("amount").GetString().Should().Be("5555");
    }

    [Fact]
    public async Task CreateCheckoutAsync_ResponseFailure_Throws()
    {
        var (gw, handler) = CreateGateway();
        SetupPost(handler, "/api/checkout/url",
            """{"response":{"response_status":"failure","error_message":"invalid merchant"}}""");

        var act = () => gw.CreateCheckoutAsync(Guid.NewGuid(), 20m, "GEL", "Test");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*invalid merchant*");
    }

    // ── HandleWebhookAsync ───────────────────────────────────────────────

    [Fact]
    public async Task HandleWebhookAsync_KnownDocVector_VerifiesSignature()
    {
        // Canonical example from docs.flitt.com/api/building-signature with secret "test".
        // Signature computed independently: sha1("test|1000|GEL|1549901|Test payment|TestOrder2|http://myshop/callback/")
        const string knownSignature = "cd0edb710cbbdb6c2a4d965cdb91fdfabc343215";
        var (gw, _) = CreateGateway();

        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["amount"] = "1000",
            ["currency"] = "GEL",
            ["merchant_id"] = "1549901",
            ["order_desc"] = "Test payment",
            ["order_id"] = "TestOrder2",
            ["server_callback_url"] = "http://myshop/callback/",
            ["signature"] = knownSignature,
        });

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.ProviderTransactionId.Should().Be("TestOrder2");
    }

    [Fact]
    public async Task HandleWebhookAsync_ApprovedStatus_MapsToSuccess()
    {
        var (gw, _) = CreateGateway();
        var orderId = Guid.NewGuid().ToString();

        // Fields (sorted by key): amount, currency, merchant_id, order_id, order_status
        var sig = Sign("test", "3000", "GEL", "1549901", orderId, "approved");
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["amount"] = "3000",
            ["currency"] = "GEL",
            ["merchant_id"] = "1549901",
            ["order_id"] = orderId,
            ["order_status"] = "approved",
            ["signature"] = sig,
        });

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.Status.Should().Be("success");
        result.ProviderTransactionId.Should().Be(orderId);
        result.Amount.Should().Be(30m); // 3000 tetri → 30.00 GEL
    }

    [Theory]
    [InlineData("declined", "failed")]
    [InlineData("expired", "failed")]
    [InlineData("reversed", "failed")]
    [InlineData("processing", "processing")]
    [InlineData("created", "processing")]
    public async Task HandleWebhookAsync_MapsOrderStatus(string orderStatus, string expected)
    {
        var (gw, _) = CreateGateway();
        var orderId = Guid.NewGuid().ToString();
        var sig = Sign("test", "1000", "1549901", orderId, orderStatus); // amount, merchant_id, order_id, order_status
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["amount"] = "1000",
            ["merchant_id"] = "1549901",
            ["order_id"] = orderId,
            ["order_status"] = orderStatus,
            ["signature"] = sig,
        });

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.Status.Should().Be(expected);
    }

    [Fact]
    public async Task HandleWebhookAsync_TamperedSignature_ReturnsNull()
    {
        var (gw, _) = CreateGateway();
        var payload = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["amount"] = "1000",
            ["order_id"] = "ORD-1",
            ["order_status"] = "approved",
            ["signature"] = "0000000000000000000000000000000000000000",
        });

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().BeNull();
    }

    [Fact]
    public async Task HandleWebhookAsync_FormUrlEncodedBody_Parses()
    {
        var (gw, _) = CreateGateway();
        var orderId = "ORD-42";
        var sig = Sign("test", "500", orderId, "approved"); // amount, order_id, order_status
        var payload = $"amount=500&order_id={orderId}&order_status=approved&signature={sig}";

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.Status.Should().Be("success");
    }

    [Fact]
    public async Task HandleWebhookAsync_EmptyPayload_ReturnsNull()
    {
        var (gw, _) = CreateGateway();
        var result = await gw.HandleWebhookAsync("", "");
        result.Should().BeNull();
    }

    // ── GetStatusAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task GetStatusAsync_ApprovedResponse_MapsToSuccess()
    {
        var (gw, handler) = CreateGateway();
        var orderId = Guid.NewGuid().ToString();
        var sig = Sign("test", "2000", orderId, "approved"); // amount, order_id, order_status
        var responseJson = JsonSerializer.Serialize(new
        {
            response = new Dictionary<string, string>
            {
                ["amount"] = "2000",
                ["order_id"] = orderId,
                ["order_status"] = "approved",
                ["signature"] = sig,
            },
        });
        SetupPost(handler, "/api/status/order_id", responseJson);

        var result = await gw.GetStatusAsync(orderId);

        result.Should().NotBeNull();
        result!.Status.Should().Be("success");
        result.ProviderTransactionId.Should().Be(orderId);
    }

    [Fact]
    public async Task GetStatusAsync_NoOrderStatus_ReturnsProcessing()
    {
        var (gw, handler) = CreateGateway();
        SetupPost(handler, "/api/status/order_id",
            """{"response":{"response_status":"failure","error_message":"order not found"}}""");

        var result = await gw.GetStatusAsync("missing-order");

        result.Should().NotBeNull();
        result!.Status.Should().Be("processing");
    }

    // ── RefundAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task RefundAsync_ReturnsManualNote()
    {
        var (gw, _) = CreateGateway();
        var result = await gw.RefundAsync("ORD-1", 20m, "customer request");
        result.Succeeded.Should().BeFalse();
        result.Notes.Should().Contain("manual");
    }
}
