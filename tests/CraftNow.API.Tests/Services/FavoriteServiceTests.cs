using FluentAssertions;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class FavoriteServiceTests
{
    // 1
    [Fact]
    public async Task ToggleFavoriteAsync_NotFavorited_AddsFavorite()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.ToggleFavoriteAsync(customer.Id, craftsman.Id);

        // Assert
        result.Should().BeTrue();
        db.Favorites.Should().ContainSingle();
    }

    // 2
    [Fact]
    public async Task ToggleFavoriteAsync_AlreadyFavorited_RemovesFavorite()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Favorites.Add(new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = customer.Id,
            CraftsmanId = craftsman.Id
        });
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.ToggleFavoriteAsync(customer.Id, craftsman.Id);

        // Assert
        result.Should().BeFalse();
        db.Favorites.Should().BeEmpty();
    }

    // 3
    [Fact]
    public async Task ToggleFavoriteAsync_ReturnsCorrectBool()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act - first toggle adds (true), second removes (false)
        var firstResult = await sut.ToggleFavoriteAsync(customer.Id, craftsman.Id);
        var secondResult = await sut.ToggleFavoriteAsync(customer.Id, craftsman.Id);

        // Assert
        firstResult.Should().BeTrue();
        secondResult.Should().BeFalse();
    }

    // 4
    [Fact]
    public async Task GetFavoritesAsync_NoFavorites_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.GetFavoritesAsync(customer.Id);

        // Assert
        result.Should().BeEmpty();
    }

    // 5
    [Fact]
    public async Task GetFavoritesAsync_HasFavorites_ReturnsCraftsmanProfiles()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman1 = TestDataSeeder.CreateCraftsman(firstName: "Bob", lastName: "Builder", phone: "+995591111111");
        var craftsman2 = TestDataSeeder.CreateCraftsman(firstName: "Jane", lastName: "Fixer", phone: "+995592222222");
        db.Users.AddRange(customer, craftsman1, craftsman2);
        db.Favorites.Add(new Favorite { Id = Guid.NewGuid(), UserId = customer.Id, CraftsmanId = craftsman1.Id });
        db.Favorites.Add(new Favorite { Id = Guid.NewGuid(), UserId = customer.Id, CraftsmanId = craftsman2.Id });
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.GetFavoritesAsync(customer.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Select(r => r.FullName).Should().Contain("Bob Builder");
        result.Select(r => r.FullName).Should().Contain("Jane Fixer");
    }

    // 6
    [Fact]
    public async Task IsFavoritedAsync_Favorited_ReturnsTrue()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Favorites.Add(new Favorite { Id = Guid.NewGuid(), UserId = customer.Id, CraftsmanId = craftsman.Id });
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.IsFavoritedAsync(customer.Id, craftsman.Id);

        // Assert
        result.Should().BeTrue();
    }

    // 7
    [Fact]
    public async Task IsFavoritedAsync_NotFavorited_ReturnsFalse()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        // Act
        var result = await sut.IsFavoritedAsync(customer.Id, craftsman.Id);

        // Assert
        result.Should().BeFalse();
    }

    // 8 — Anti-bypass: favorites must NOT leak craftsman phone/WhatsApp.
    [Fact]
    public async Task GetFavoritesAsync_DoesNotExposePhoneNumbers()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman(phone: "+995591234567");
        db.Users.AddRange(customer, craftsman);
        db.Favorites.Add(new Favorite { Id = Guid.NewGuid(), UserId = customer.Id, CraftsmanId = craftsman.Id });
        await db.SaveChangesAsync();
        var sut = new FavoriteService(db);

        var result = await sut.GetFavoritesAsync(customer.Id);

        var dto = result.Should().ContainSingle().Subject;
        dto.PhoneNumber.Should().BeEmpty("favorites must not leak phone numbers");
        dto.WhatsAppLink.Should().BeEmpty("favorites must not leak WhatsApp links");
    }
}
