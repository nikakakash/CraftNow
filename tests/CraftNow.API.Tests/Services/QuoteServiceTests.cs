using CraftNow.API.Models.DTOs.Quotes;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;

namespace CraftNow.API.Tests.Services;

public class QuoteServiceTests
{
    [Fact]
    public async Task CreateAsync_SumsLineItems()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new QuoteService(db, TestDoubles.NoOpNotifications());
        var dto = await sut.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "Bathroom job",
            LineItems =
            [
                new CreateQuoteLineItem { Description = "Pipes", UnitPrice = 100, Quantity = 2 },
                new CreateQuoteLineItem { Description = "Labour", UnitPrice = 50, Quantity = 3 },
            ]
        });

        dto.Total.Should().Be(350);
        dto.LineItems.Should().HaveCount(2);
        dto.Status.Should().Be(QuoteStatus.Draft);
    }

    [Fact]
    public async Task CreateAsync_WithNoLineItems_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new QuoteService(db, TestDoubles.NoOpNotifications());
        var act = () => sut.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "Empty",
            LineItems = []
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task SendAsync_MovesDraftToSent()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new QuoteService(db, TestDoubles.NoOpNotifications());
        var quote = await sut.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "Test",
            LineItems = [new CreateQuoteLineItem { Description = "x", UnitPrice = 10, Quantity = 1 }],
        });

        var sent = await sut.SendAsync(quote.Id, craftsman.Id);
        sent.Status.Should().Be(QuoteStatus.Sent);
        sent.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_AlreadySent_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new QuoteService(db, TestDoubles.NoOpNotifications());
        var quote = await sut.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "Test",
            LineItems = [new CreateQuoteLineItem { Description = "x", UnitPrice = 10, Quantity = 1 }],
        });
        await sut.SendAsync(quote.Id, craftsman.Id);

        var act = () => sut.SendAsync(quote.Id, craftsman.Id);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task AcceptQuote_ByCustomer_SetsAccepted()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(craftsman, customer);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "x",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new QuoteService(db, TestDoubles.NoOpNotifications());
        var quote = await sut.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            BookingId = booking.Id,
            Title = "Deal",
            LineItems = [new CreateQuoteLineItem { Description = "w", UnitPrice = 100, Quantity = 1 }],
        });
        await sut.SendAsync(quote.Id, craftsman.Id);

        var accepted = await sut.SetStatusAsync(quote.Id, customer.Id, QuoteStatus.Accepted);
        accepted.Status.Should().Be(QuoteStatus.Accepted);
        accepted.AcceptedAt.Should().NotBeNull();
    }
}
