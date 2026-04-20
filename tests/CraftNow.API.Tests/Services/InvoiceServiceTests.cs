using CraftNow.API.Models.DTOs.Quotes;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;

namespace CraftNow.API.Tests.Services;

public class InvoiceServiceTests
{
    [Fact]
    public async Task RenderQuotePdfAsync_ReturnsPdfBytes()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var quoteService = new QuoteService(db, TestDoubles.NoOpNotifications());
        var quote = await quoteService.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "PDF test",
            Notes = "Thank you for your business.",
            Currency = "GEL",
            LineItems =
            [
                new CreateQuoteLineItem { Description = "Install faucet", UnitPrice = 80m, Quantity = 1 },
                new CreateQuoteLineItem { Description = "Call-out fee", UnitPrice = 20m, Quantity = 1 },
            ]
        });

        var sut = new InvoiceService(db);
        var bytes = await sut.RenderQuotePdfAsync(quote.Id, craftsman.Id);

        bytes.Should().NotBeNullOrEmpty();
        bytes.Length.Should().BeGreaterThan(500);
        // PDF file header
        bytes.Take(4).Should().Equal(new byte[] { 0x25, 0x50, 0x44, 0x46 });
    }

    [Fact]
    public async Task RenderQuotePdfAsync_UnauthorizedUser_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var stranger = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(craftsman, stranger);
        await db.SaveChangesAsync();

        var quoteService = new QuoteService(db, TestDoubles.NoOpNotifications());
        var quote = await quoteService.CreateAsync(craftsman.Id, new CreateQuoteRequest
        {
            Title = "x",
            LineItems = [new CreateQuoteLineItem { Description = "x", UnitPrice = 1, Quantity = 1 }],
        });

        var sut = new InvoiceService(db);
        var act = () => sut.RenderQuotePdfAsync(quote.Id, stranger.Id);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
