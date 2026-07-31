using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class RefreshTokenServiceTests
{
    private static IConfiguration BuildConfig(
        string refreshDays = "30",
        string absoluteDays = "90",
        string graceSeconds = "60") =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:RefreshTokenDays"] = refreshDays,
                ["Jwt:RefreshTokenAbsoluteDays"] = absoluteDays,
                ["Jwt:RefreshTokenGraceSeconds"] = graceSeconds
            }!)
            .Build();

    private static RefreshTokenService NewService(ApplicationDbContext db, IConfiguration? config = null) =>
        new(db, config ?? BuildConfig(), NullLogger<RefreshTokenService>.Instance);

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

        var sut = NewService(db);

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

        var sut = NewService(db);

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
    public async Task RotateAsync_ReusingRevokedTokenWithinGraceWindow_IssuesNewTokenWithoutRevokingFamily()
    {
        // A client whose response was dropped retries with the token it still holds. That
        // is not an attack, so it must not trigger breach detection. Auth0 calls this the
        // "Rotation Overlap Period".
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db);

        var first = await sut.IssueAsync(user.Id, null, null);
        var rotated = await sut.RotateAsync(first.RawToken, null, null);

        // Immediate replay — comfortably inside the 60s window.
        var replay = await sut.RotateAsync(first.RawToken, null, null);

        replay.Should().NotBeNull();
        replay!.Value.NewToken.RawToken.Should().NotBe(first.RawToken);

        // The successor from the first rotation must still work — the family is intact.
        var successorStillValid = await sut.RotateAsync(rotated!.Value.NewToken.RawToken, null, null);
        successorStillValid.Should().NotBeNull();
    }

    [Fact]
    public async Task RotateAsync_ReusingRevokedTokenOutsideGraceWindow_RevokesEntireFamily()
    {
        // Grace window of 0 so any replay counts as reuse without needing to wait.
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db, BuildConfig(graceSeconds: "0"));

        var first = await sut.IssueAsync(user.Id, null, null);
        var rotated = await sut.RotateAsync(first.RawToken, null, null);

        // Backdate the revocation so it is unambiguously outside the window.
        var oldToken = db.RefreshTokens.Single(t => t.RevokedAt != null);
        oldToken.RevokedAt = DateTime.UtcNow.AddMinutes(-5);
        await db.SaveChangesAsync();

        var reuse = await sut.RotateAsync(first.RawToken, "203.0.113.9", "Attacker/1.0");

        reuse.Should().BeNull();
        // RFC 9700: the whole chain dies, including the successor the real user holds.
        db.RefreshTokens.Should().OnlyContain(t => t.RevokedAt != null);

        var successorAfterBreach = await sut.RotateAsync(rotated!.Value.NewToken.RawToken, null, null);
        successorAfterBreach.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_TokenRevokedByLogout_ReturnsNullWithoutRevokingOtherSessions()
    {
        // Logout revokes without rotating, so ReplacedByTokenHash stays null. Replaying a
        // logged-out token is the user's own doing — it must not nuke their other devices.
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db);

        var phone = await sut.IssueAsync(user.Id, null, "Phone/1.0");
        var laptop = await sut.IssueAsync(user.Id, null, "Laptop/1.0");

        await sut.RevokeAsync(phone.RawToken);

        var replayAfterLogout = await sut.RotateAsync(phone.RawToken, null, null);
        replayAfterLogout.Should().BeNull();

        // The other session survives.
        var laptopStillValid = await sut.RotateAsync(laptop.RawToken, null, null);
        laptopStillValid.Should().NotBeNull();
    }

    [Fact]
    public async Task RotateAsync_DoesNotExtendAbsoluteExpiry()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db);

        var first = await sut.IssueAsync(user.Id, null, null);
        var originalAbsolute = db.RefreshTokens.Single().AbsoluteExpiresAt;

        // Rotate twice down the same chain.
        var second = await sut.RotateAsync(first.RawToken, null, null);
        second.Should().NotBeNull();
        var third = await sut.RotateAsync(second!.Value.NewToken.RawToken, null, null);
        third.Should().NotBeNull();

        // Three rows, one chain, one unchanged deadline. If rotation extended the
        // absolute expiry, an attacker refreshing on a schedule would hold the session
        // forever and the cap would be decorative.
        db.RefreshTokens.Should().HaveCount(3);
        db.RefreshTokens.Should().OnlyContain(t => t.AbsoluteExpiresAt == originalAbsolute);

        // The sliding expiry, by contrast, DOES move forward on each rotation.
        db.RefreshTokens.OrderByDescending(t => t.CreatedAt).First()
            .ExpiresAt.Should().BeOnOrAfter(first.ExpiresAt);
    }

    [Fact]
    public async Task RotateAsync_PastAbsoluteExpiry_ReturnsNullEvenWhenSlidingExpiryIsFuture()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db);
        var issued = await sut.IssueAsync(user.Id, null, null);

        // Sliding expiry still 30 days out; the absolute ceiling has passed.
        var token = db.RefreshTokens.Single();
        token.AbsoluteExpiresAt = DateTime.UtcNow.AddDays(-1);
        await db.SaveChangesAsync();

        token.ExpiresAt.Should().BeAfter(DateTime.UtcNow);

        var result = await sut.RotateAsync(issued.RawToken, null, null);
        result.Should().BeNull();
    }

    [Fact]
    public async Task IssueAsync_SetsAbsoluteExpiryFromConfig()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db, BuildConfig(absoluteDays: "90"));
        await sut.IssueAsync(user.Id, null, null);

        db.RefreshTokens.Single().AbsoluteExpiresAt
            .Should().BeCloseTo(DateTime.UtcNow.AddDays(90), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task IssueAsync_ReportsEarlierOfSlidingAndAbsoluteExpiry()
    {
        // Absolute shorter than sliding — the client should be told the real deadline.
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db, BuildConfig(refreshDays: "30", absoluteDays: "7"));
        var issued = await sut.IssueAsync(user.Id, null, null);

        issued.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task RotateAsync_BannedUser_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var user = SeedUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = NewService(db);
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

        var sut = NewService(db);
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

        var sut = NewService(db);
        await sut.IssueAsync(user.Id, null, null);
        await sut.IssueAsync(user.Id, null, null);
        await sut.IssueAsync(user.Id, null, null);

        await sut.RevokeAllForUserAsync(user.Id);

        db.RefreshTokens.Should().OnlyContain(t => t.RevokedAt != null);
    }
}
