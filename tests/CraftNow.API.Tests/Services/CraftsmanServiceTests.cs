using FluentAssertions;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class CraftsmanServiceTests
{
    [Fact]
    public async Task GetCraftsmenAsync_NoCraftsmen_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCraftsmenAsync_HasCraftsmen_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(c1, c2);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCraftsmenAsync_FilterByTrade_ReturnsOnlyMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var plumber = TestDataSeeder.CreateCraftsman(
            trades: [TradeType.Plumber], phone: "+995591000001");
        var electrician = TestDataSeeder.CreateCraftsman(
            trades: [TradeType.Electrician], phone: "+995591000002");
        db.Users.AddRange(plumber, electrician);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync(TradeType.Plumber);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Id.Should().Be(plumber.Id);
    }

    [Fact]
    public async Task GetCraftsmenAsync_FilterByTrade_NoMatch_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var plumber = TestDataSeeder.CreateCraftsman(trades: [TradeType.Plumber]);
        db.Users.Add(plumber);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync(TradeType.Carpenter);

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCraftsmenAsync_NullTradeFilter_ReturnsAllCraftsmen()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var c1 = TestDataSeeder.CreateCraftsman(
            trades: [TradeType.Plumber], phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(
            trades: [TradeType.Electrician], phone: "+995591000002");
        db.Users.AddRange(c1, c2);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync(null);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCraftsmenAsync_CalculatesAverageRating_WithReviews()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var r1 = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 4);
        var r2 = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 2);
        db.Reviews.AddRange(r1, r2);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].AverageRating.Should().Be(3.0);
    }

    [Fact]
    public async Task GetCraftsmenAsync_NoReviews_AverageRatingIsZero()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].AverageRating.Should().Be(0);
    }

    [Fact]
    public async Task GetCraftsmenAsync_CalculatesReviewCount()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 4));
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items[0].ReviewCount.Should().Be(3);
    }

    [Fact]
    public async Task GetCraftsmenAsync_DoesNotIncludeCustomers()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Id.Should().Be(craftsman.Id);
    }

    [Fact]
    public async Task GetCraftsmenAsync_MapsAllFieldsCorrectly()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman(
            firstName: "Gio",
            lastName: "Beridze",
            trades: [TradeType.Plumber, TradeType.Electrician]);
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmenAsync();

        // Assert
        var dto = result.Items.Should().ContainSingle().Subject;
        dto.Id.Should().Be(craftsman.Id);
        dto.FullName.Should().Be("Gio Beridze");
        // Anti-bypass: contact is never exposed through the public browse DTO.
        dto.PhoneNumber.Should().BeEmpty();
        dto.WhatsAppLink.Should().BeEmpty();
        dto.City.Should().Be(craftsman.City);
        dto.Bio.Should().Be(craftsman.Bio);
        dto.IsAvailable.Should().Be(craftsman.IsAvailable);
        dto.Trades.Should().BeEquivalentTo([TradeType.Plumber, TradeType.Electrician]);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_ExistingCraftsman_ReturnsDto()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(craftsman.Id);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_NonExistentId_ReturnsNull()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmanByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_CustomerIdProvided_ReturnsNull()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmanByIdAsync(customer.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_CalculatesAverageRating()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3));
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        // Assert
        result.Should().NotBeNull();
        result!.AverageRating.Should().Be(4.0);
        result.ReviewCount.Should().Be(2);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_ReturnsRatingBreakdown()
    {
        // The profile page's star histogram reads this. It used to be counted client-side
        // from the full review array; now that reviews are paginated the client only holds
        // one page, so the breakdown has to be authoritative here.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 4),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 1));
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        result.Should().NotBeNull();
        // index 0 = 1★ .. index 4 = 5★
        result!.RatingBreakdown.Should().Equal(1, 0, 0, 1, 3);
        result.ReviewCount.Should().Be(5);
        // Average must stay consistent with the buckets it is now derived from.
        result.AverageRating.Should().Be(4.0);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_NoReviews_BreakdownIsAllZeros()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        result.Should().NotBeNull();
        result!.RatingBreakdown.Should().Equal(0, 0, 0, 0, 0);
        result.AverageRating.Should().Be(0);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_MapsAllFields()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman(
            firstName: "Gio",
            lastName: "Beridze",
            trades: [TradeType.Carpenter]);
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        // Act
        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(craftsman.Id);
        result.FullName.Should().Be("Gio Beridze");
        // Anti-bypass: contact is never exposed through the public browse DTO.
        result.PhoneNumber.Should().BeEmpty();
        result.WhatsAppLink.Should().BeEmpty();
        result.City.Should().Be(craftsman.City);
        result.Bio.Should().Be(craftsman.Bio);
        result.IsAvailable.Should().BeTrue();
        result.Trades.Should().BeEquivalentTo([TradeType.Carpenter]);
        result.AverageRating.Should().Be(0);
        result.ReviewCount.Should().Be(0);
    }

    // --- Verification Visibility Tests ---

    [Fact]
    public async Task GetCraftsmenAsync_ExcludesUnverifiedCraftsmen()
    {
        using var db = TestDbContextFactory.Create();
        var verified = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var unverified = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        unverified.IsVerified = false;
        unverified.VerificationStatus = VerificationStatus.Pending;
        db.Users.AddRange(verified, unverified);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        var result = await sut.GetCraftsmenAsync();

        result.Items.Should().ContainSingle();
        result.Items[0].Id.Should().Be(verified.Id);
    }

    [Fact]
    public async Task GetCraftsmanByIdAsync_UnverifiedCraftsman_ReturnsNull()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = false;
        craftsman.VerificationStatus = VerificationStatus.Pending;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        var result = await sut.GetCraftsmanByIdAsync(craftsman.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetMapPinsAsync_ExcludesUnverifiedCraftsmen()
    {
        using var db = TestDbContextFactory.Create();
        var verified = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        verified.MapPresenceMode = MapPresenceMode.Static;
        verified.ServiceLatitude = 41.7151;
        verified.ServiceLongitude = 44.8271;

        var unverified = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        unverified.IsVerified = false;
        unverified.VerificationStatus = VerificationStatus.Pending;
        unverified.MapPresenceMode = MapPresenceMode.Static;
        unverified.ServiceLatitude = 41.7;
        unverified.ServiceLongitude = 44.8;

        db.Users.AddRange(verified, unverified);
        await db.SaveChangesAsync();
        var sut = new CraftsmanService(db);

        var result = await sut.GetMapPinsAsync();

        result.Should().ContainSingle();
        result[0].Id.Should().Be(verified.Id);
    }
}
