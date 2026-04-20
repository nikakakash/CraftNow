using FluentAssertions;
using Microsoft.Extensions.Configuration;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class RefreshTokenServiceTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:RefreshTokenDays"] = "30"
            }!)
            .Build();

    private static ApplicationUser SeedUser(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        UserName = "+995591000000",
        PhoneNumber = "+995591000000",
        Email = "test@example.com",
        FirstName = "Test",
        LastName = "User",
        Role = UserRole.Customer,
        SecurityStamp = Guid.NewGuid().ToString()
    };

    [Fact]
    public async Task IssueAsync_CreatesPersistedRecord_AndReturnsRawToken()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());

        var result = await sut.IssueAsync(user.Id, "127.0.0.1", "UnitTest/1.0");

        result.RawToken.Should().NotBeNullOrWhiteSpace();
        result.ExpiresAt.Should().BeAfter(DateTime.UtcNow);

        db.RefreshTokens.Should().ContainSingle()
            .Which.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task RotateAsync_ValidToken_RevokesOldAndReturnsNew()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());

        var first = await sut.IssueAsync(user.Id, "127.0.0.1", "UnitTest/1.0");
        var rotated = await sut.RotateAsync(first.RawToken, "127.0.0.1", "UnitTest/1.0");

        rotated.Should().NotBeNull();
        rotated!.Value.User.Id.Should().Be(user.Id);
        rotated.Value.NewToken.RawToken.Should().NotBe(first.RawToken);

        db.RefreshTokens.Should().HaveCount(2);
        var old = db.RefreshTokens.OrderBy(t => t.CreatedAt).First();
        old.RevokedAt.Should().NotBeNull();
        old.ReplacedByTokenHash.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RotateAsync_ReusingRevokedToken_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());

        var first = await sut.IssueAsync(user.Id, null, null);
        await sut.RotateAsync(first.RawToken, null, null);

        // Attempting to reuse the original (now revoked) token must fail.
        var reuse = await sut.RotateAsync(first.RawToken, null, null);

        reuse.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_BannedUser_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());
        var issued = await sut.IssueAsync(user.Id, null, null);

        user.IsBanned = true;
        await db.SaveChangesAsync();

        var result = await sut.RotateAsync(issued.RawToken, null, null);
        result.Should().BeNull();
    }

    [Fact]
    public async Task RevokeAsync_MarksTokenRevoked()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());
        var issued = await sut.IssueAsync(user.Id, null, null);

        await sut.RevokeAsync(issued.RawToken);

        db.RefreshTokens.Single().RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task RevokeAllForUserAsync_RevokesEveryActiveToken()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new RefreshTokenService(db, BuildConfig());
        await sut.IssueAsync(user.Id, null, null);
        await sut.IssueAsync(user.Id, null, null);
        await sut.IssueAsync(user.Id, null, null);

        await sut.RevokeAllForUserAsync(user.Id);

        db.RefreshTokens.Should().OnlyContain(t => t.RevokedAt != null);
    }
}
