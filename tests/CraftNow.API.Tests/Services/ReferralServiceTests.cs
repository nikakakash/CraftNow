using CraftNow.API.Models.Entities;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CraftNow.API.Tests.Services;

public class ReferralServiceTests
{
    [Fact]
    public async Task GetOrCreateForUserAsync_ReturnsSameCodeOnRepeatedCalls()
    {
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new ReferralService(db, NullLogger<ReferralService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var first = await sut.GetOrCreateForUserAsync(user.Id);
        var second = await sut.GetOrCreateForUserAsync(user.Id);

        first.Code.Should().NotBeNullOrWhiteSpace();
        first.Code.Should().Be(second.Code);
    }

    [Fact]
    public async Task RedeemAsync_Valid_MarksRedeemed()
    {
        using var db = TestDbContextFactory.Create();
        var owner = TestDataSeeder.CreateCustomer();
        var redeemer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(owner, redeemer);
        await db.SaveChangesAsync();

        var sut = new ReferralService(db, NullLogger<ReferralService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var code = await sut.GetOrCreateForUserAsync(owner.Id);

        var redeemed = await sut.RedeemAsync(redeemer.Id, code.Code);

        redeemed.Should().NotBeNull();
        redeemed!.Status.Should().Be(ReferralStatus.Redeemed);
        redeemed.RedeemedById.Should().Be(redeemer.Id);
    }

    [Fact]
    public async Task RedeemAsync_SelfReferral_Rejected()
    {
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new ReferralService(db, NullLogger<ReferralService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var code = await sut.GetOrCreateForUserAsync(user.Id);

        var redeemed = await sut.RedeemAsync(user.Id, code.Code);
        redeemed.Should().BeNull();
    }

    [Fact]
    public async Task RedeemAsync_AlreadyRedeemedOnce_RejectsSecondAttempt()
    {
        using var db = TestDbContextFactory.Create();
        var ownerA = TestDataSeeder.CreateCustomer();
        var ownerB = TestDataSeeder.CreateCustomer();
        var redeemer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(ownerA, ownerB, redeemer);
        await db.SaveChangesAsync();

        var sut = new ReferralService(db, NullLogger<ReferralService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var codeA = await sut.GetOrCreateForUserAsync(ownerA.Id);
        var codeB = await sut.GetOrCreateForUserAsync(ownerB.Id);

        var first = await sut.RedeemAsync(redeemer.Id, codeA.Code);
        var second = await sut.RedeemAsync(redeemer.Id, codeB.Code);

        first.Should().NotBeNull();
        second.Should().BeNull();
    }

    [Fact]
    public async Task RedeemAsync_InvalidCode_ReturnsNull()
    {
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var sut = new ReferralService(db, NullLogger<ReferralService>.Instance, TestDoubles.NoOpNotifications(), TestDoubles.NoOpCreditService());
        var result = await sut.RedeemAsync(user.Id, "NOPE");
        result.Should().BeNull();
    }
}
