using System.Net;
using System.Text.Json;
using CraftNow.API.Infrastructure.Payments;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Protected;

namespace CraftNow.API.Tests.Infrastructure;

public class BogIPayGatewayTests
{
    private static readonly BogIPayOptions DefaultOptions = new()
    {
        ClientId = "test-client-id",
        ClientSecret = "test-client-secret",
        BaseUrl = "https://ipay.ge/opay/api/v1",
        RedirectUrl = "http://localhost:3000/payments/result",
    };

    private static (BogIPayGateway gateway, Mock<HttpMessageHandler> handler) CreateGateway(
        BogIPayOptions? options = null)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        var httpClient = new HttpClient(handlerMock.Object);
        var gw = new BogIPayGateway(
            options ?? DefaultOptions,
            httpClient,
            NullLogger<BogIPayGateway>.Instance);
        return (gw, handlerMock);
    }

    private static void SetupTokenResponse(Mock<HttpMessageHandler> handler)
    {
        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("oauth2/token")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    access_token = "test-bearer-token",
                    token_type = "Bearer",
                    expires_in = 3600,
                })),
            });
    }

    // -----------------------------------------------------------------------
    // Constructor
    // -----------------------------------------------------------------------
    [Fact]
    public void Constructor_MissingCredentials_Throws()
    {
        var opts = new BogIPayOptions { ClientId = "", ClientSecret = "" };
        var act = () => CreateGateway(opts);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*credentials*missing*");
    }

    [Fact]
    public void ProviderName_ReturnsBogIPay()
    {
        var (gw, _) = CreateGateway();
        gw.ProviderName.Should().Be("BogIPay");
    }

    // -----------------------------------------------------------------------
    // CreateCheckoutAsync
    // -----------------------------------------------------------------------
    [Fact]
    public async Task CreateCheckoutAsync_Success_ReturnsCheckoutUrl()
    {
        var (gw, handler) = CreateGateway();
        SetupTokenResponse(handler);

        // Mock the checkout order creation
        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/orders")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    status = "created",
                    payment_hash = "abc123hash",
                    order_id = "BOG-ORDER-001",
                    links = new[]
                    {
                        new { href = "https://ipay.ge/opay/api/v1/checkout/BOG-ORDER-001", rel = "self", method = "GET" },
                        new { href = "https://ipay.ge/checkout/BOG-ORDER-001", rel = "approve", method = "REDIRECT" },
                    },
                })),
            });

        var bookingId = Guid.NewGuid();
        var result = await gw.CreateCheckoutAsync(bookingId, 150.00m, "GEL", "Plumbing service");

        result.RequiresAction.Should().BeTrue();
        result.CheckoutUrl.Should().Be("https://ipay.ge/checkout/BOG-ORDER-001");
        result.ProviderTransactionId.Should().Be("BOG-ORDER-001");
        result.Notes.Should().Be("abc123hash");
    }

    [Fact]
    public async Task CreateCheckoutAsync_BogReturnsError_Throws()
    {
        var (gw, handler) = CreateGateway();
        SetupTokenResponse(handler);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/orders")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("{\"error\":\"invalid request\"}"),
            });

        var act = () => gw.CreateCheckoutAsync(Guid.NewGuid(), 100m, "GEL", "Test");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*checkout*failed*400*");
    }

    [Fact]
    public async Task CreateCheckoutAsync_MissingApproveLink_Throws()
    {
        var (gw, handler) = CreateGateway();
        SetupTokenResponse(handler);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/orders")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    status = "created",
                    payment_hash = "hash",
                    order_id = "ORD-1",
                    links = new[]
                    {
                        new { href = "https://ipay.ge/self", rel = "self", method = "GET" },
                    },
                })),
            });

        var act = () => gw.CreateCheckoutAsync(Guid.NewGuid(), 50m, "GEL", "Test");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*approve link*");
    }

    // -----------------------------------------------------------------------
    // RefundAsync
    // -----------------------------------------------------------------------
    [Fact]
    public async Task RefundAsync_Success_ReturnsSucceeded()
    {
        var (gw, handler) = CreateGateway();
        SetupTokenResponse(handler);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/refund")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"success\"}"),
            });

        var result = await gw.RefundAsync("BOG-ORDER-001", 50m, "Customer requested");

        result.Succeeded.Should().BeTrue();
        result.ProviderRefundId.Should().Be("BOG-ORDER-001");
    }

    [Fact]
    public async Task RefundAsync_BogReturnsError_ReturnsFailed()
    {
        var (gw, handler) = CreateGateway();
        SetupTokenResponse(handler);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/refund")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("{\"error\":\"invalid order\"}"),
            });

        var result = await gw.RefundAsync("BOG-INVALID", 50m, "Test");

        result.Succeeded.Should().BeFalse();
        result.Notes.Should().Contain("400");
    }

    // -----------------------------------------------------------------------
    // HandleWebhookAsync
    // -----------------------------------------------------------------------
    [Fact]
    public async Task HandleWebhookAsync_ValidPayload_ReturnsEvent()
    {
        var (gw, _) = CreateGateway();

        var payload = "status=success&order_id=BOG-ORDER-001&payment_hash=abc123" +
                      "&shop_order_id=some-booking-id&ipay_payment_id=IPAY-001" +
                      "&payment_method=GC_CARD&card_type=VISA&pan=****1234&transaction_id=TXN-001";

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.ProviderTransactionId.Should().Be("BOG-ORDER-001");
        result.Status.Should().Be("success");
        result.Type.Should().Be("payment");
        result.Metadata["payment_hash"].Should().Be("abc123");
        result.Metadata["payment_method"].Should().Be("GC_CARD");
        result.Metadata["card_type"].Should().Be("VISA");
    }

    [Fact]
    public async Task HandleWebhookAsync_ErrorStatus_ReturnsErrorEvent()
    {
        var (gw, _) = CreateGateway();

        var payload = "status=error&order_id=BOG-ORDER-002&payment_hash=xyz" +
                      "&status_description=Card+declined";

        var result = await gw.HandleWebhookAsync(payload, "");

        result.Should().NotBeNull();
        result!.Status.Should().Be("error");
        result.Metadata["status_description"].Should().Be("Card declined");
    }

    [Fact]
    public async Task HandleWebhookAsync_EmptyPayload_ReturnsNull()
    {
        var (gw, _) = CreateGateway();

        var result = await gw.HandleWebhookAsync("", "");

        result.Should().BeNull();
    }

    [Fact]
    public async Task HandleWebhookAsync_MissingOrderId_ReturnsNull()
    {
        var (gw, _) = CreateGateway();

        var result = await gw.HandleWebhookAsync("status=success&payment_hash=abc", "");

        result.Should().BeNull();
    }

    [Fact]
    public async Task HandleWebhookAsync_MissingStatus_ReturnsNull()
    {
        var (gw, _) = CreateGateway();

        var result = await gw.HandleWebhookAsync("order_id=BOG-001&payment_hash=abc", "");

        result.Should().BeNull();
    }

    // -----------------------------------------------------------------------
    // Token caching
    // -----------------------------------------------------------------------
    [Fact]
    public async Task GetAccessToken_CachesUntilExpiry()
    {
        var (gw, handler) = CreateGateway();

        var callCount = 0;
        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("oauth2/token")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() =>
            {
                callCount++;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(new
                    {
                        access_token = "cached-token",
                        token_type = "Bearer",
                        expires_in = 3600,
                    })),
                };
            });

        // Checkout calls GetAccessTokenAsync internally — set up a checkout mock too
        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(r =>
                    r.RequestUri!.AbsolutePath.Contains("checkout/orders")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    status = "created",
                    payment_hash = "hash",
                    order_id = "ORD-1",
                    links = new[]
                    {
                        new { href = "https://ipay.ge/checkout/ORD-1", rel = "approve", method = "REDIRECT" },
                    },
                })),
            });

        // Call twice — token endpoint should only be hit once
        await gw.CreateCheckoutAsync(Guid.NewGuid(), 100m, "GEL", "Test 1");
        await gw.CreateCheckoutAsync(Guid.NewGuid(), 200m, "GEL", "Test 2");

        callCount.Should().Be(1, "token should be cached on second call");
    }
}
