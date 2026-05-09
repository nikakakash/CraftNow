using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models.DTOs.Payments;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CraftNow.API.Tests.Services;

public class PaymentsServiceTests
{
    [Fact]
    public async Task CreateForBookingAsync_WithNoOpGateway_MarksPaymentPayInPerson()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            Status = BookingStatus.Accepted,
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var dto = await sut.CreateForBookingAsync(customer.Id, new CreatePaymentRequest
        {
            BookingId = booking.Id,
            Amount = 120m,
            Currency = "GEL",
        });

        dto.Status.Should().Be(PaymentStatus.PayInPerson);
        dto.Provider.Should().Be("NoOp");
        dto.Amount.Should().Be(120m);
    }

    [Fact]
    public async Task CreateForBookingAsync_CalledTwice_IsIdempotent()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var req = new CreatePaymentRequest { BookingId = booking.Id, Amount = 50m };

        var first = await sut.CreateForBookingAsync(customer.Id, req);
        var second = await sut.CreateForBookingAsync(customer.Id, req);

        first.Id.Should().Be(second.Id);
        db.Payments.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateForBookingAsync_WrongCustomer_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var stranger = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, stranger, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var act = () => sut.CreateForBookingAsync(stranger.Id, new CreatePaymentRequest
        {
            BookingId = booking.Id,
            Amount = 10m,
        });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task RequestRefundAsync_RejectsUnpaidPayment()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "x",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Amount = 100m,
            Status = PaymentStatus.Pending,
            Provider = "NoOp",
        };
        db.Bookings.Add(booking);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var act = () => sut.RequestRefundAsync(customer.Id, new RefundRequestDto
        {
            PaymentId = payment.Id,
            Amount = 50m,
            Reason = "didn't show up"
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RequestRefundAsync_RejectsAmountOverPaid()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "x",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Amount = 100m,
            Status = PaymentStatus.Paid,
            Provider = "NoOp",
        };
        db.Bookings.Add(booking);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var act = () => sut.RequestRefundAsync(customer.Id, new RefundRequestDto
        {
            PaymentId = payment.Id,
            Amount = 150m,
            Reason = "too much"
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RequestRefundAsync_Valid_CreatesPendingRefund()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "x",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Amount = 100m,
            Status = PaymentStatus.Paid,
            Provider = "NoOp",
        };
        db.Bookings.Add(booking);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var refund = await sut.RequestRefundAsync(customer.Id, new RefundRequestDto
        {
            PaymentId = payment.Id,
            Amount = 40m,
            Reason = "partial dispute"
        });

        refund.Status.Should().Be(RefundStatus.Pending);
        refund.Amount.Should().Be(40m);
        db.RefundRequests.Should().HaveCount(1);
    }

    [Fact]
    public async Task HandleWebhookAsync_SuccessEvent_UpdatesStatusToPaid()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Amount = 150m,
            Status = PaymentStatus.Pending,
            Provider = "BogIPay",
            ExternalId = "BOG-ORDER-001",
        };
        db.Bookings.Add(booking);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        // Mock gateway to return a success event
        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ProviderName).Returns("BogIPay");
        gatewayMock
            .Setup(g => g.HandleWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentWebhookEvent(
                Type: "payment",
                ProviderTransactionId: "BOG-ORDER-001",
                Amount: 150m,
                Status: "success",
                Metadata: new Dictionary<string, string> { ["payment_hash"] = "abc123" }));

        var sut = new PaymentsService(db, gatewayMock.Object, NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var ok = await sut.HandleWebhookAsync("status=success&order_id=BOG-ORDER-001", "");

        ok.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Paid);
        payment.PaidAt.Should().NotBeNull();
    }

    [Fact]
    public async Task HandleWebhookAsync_ErrorEvent_UpdatesStatusToFailed()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "x",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            Amount = 100m,
            Status = PaymentStatus.Pending,
            Provider = "BogIPay",
            ExternalId = "BOG-ORDER-002",
        };
        db.Bookings.Add(booking);
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ProviderName).Returns("BogIPay");
        gatewayMock
            .Setup(g => g.HandleWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentWebhookEvent(
                Type: "payment",
                ProviderTransactionId: "BOG-ORDER-002",
                Amount: 0,
                Status: "error",
                Metadata: new Dictionary<string, string>()));

        var sut = new PaymentsService(db, gatewayMock.Object, NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var ok = await sut.HandleWebhookAsync("status=error&order_id=BOG-ORDER-002", "");

        ok.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Failed);
    }

    [Fact]
    public async Task HandleWebhookAsync_NullEvent_ReturnsFalse()
    {
        using var db = TestDbContextFactory.Create();
        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ProviderName).Returns("BogIPay");
        gatewayMock
            .Setup(g => g.HandleWebhookAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PaymentWebhookEvent?)null);

        var sut = new PaymentsService(db, gatewayMock.Object, NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());

        var ok = await sut.HandleWebhookAsync("", "");

        ok.Should().BeFalse();
    }
}
