using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models.DTOs.Payments;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());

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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());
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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());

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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());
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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());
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

        var sut = new PaymentsService(db, new NoOpPaymentGateway(), NullLogger<PaymentsService>.Instance, TestDoubles.NoOpNotifications());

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
}
