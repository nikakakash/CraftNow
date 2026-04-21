using FluentAssertions;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class CraftsmanServiceMapTests
{
    [Fact]
    public async Task GetMapPinsAsync_OptedOutCraftsman_NotReturned()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Off;
        c.ServiceLatitude = 41.7151;
        c.ServiceLongitude = 44.8271;
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMapPinsAsync_StaticCraftsmanWithCoord_IsReturned()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Static;
        c.ServiceLatitude = 41.7151;
        c.ServiceLongitude = 44.8271;
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().HaveCount(1);
        pins[0].PinType.Should().Be("static");
        pins[0].Latitude.Should().BeApproximately(41.7151, 0.005); // jittered, within ~500m
    }

    [Fact]
    public async Task GetMapPinsAsync_StaticCraftsmanWithoutCoord_Excluded()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Static;
        c.ServiceLatitude = null;
        c.ServiceLongitude = null;
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMapPinsAsync_LiveCraftsmanWithinTtl_IsReturned()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Live;
        c.CurrentLatitude = 41.7151;
        c.CurrentLongitude = 44.8271;
        c.OnlineUntil = DateTime.UtcNow.AddMinutes(10);
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().HaveCount(1);
        pins[0].PinType.Should().Be("live");
    }

    [Fact]
    public async Task GetMapPinsAsync_LiveCraftsmanAfterTtl_Excluded()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Live;
        c.CurrentLatitude = 41.7151;
        c.CurrentLongitude = 44.8271;
        c.OnlineUntil = DateTime.UtcNow.AddMinutes(-1); // expired
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMapPinsAsync_BannedCraftsman_Excluded()
    {
        using var db = TestDbContextFactory.Create();
        var c = TestDataSeeder.CreateCraftsman();
        c.MapPresenceMode = MapPresenceMode.Static;
        c.ServiceLatitude = 41.7151;
        c.ServiceLongitude = 44.8271;
        c.IsBanned = true;
        db.Users.Add(c);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync();

        pins.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMapPinsAsync_TradeFilter_ExcludesNonMatching()
    {
        using var db = TestDbContextFactory.Create();
        var plumber = TestDataSeeder.CreateCraftsman();
        plumber.MapPresenceMode = MapPresenceMode.Static;
        plumber.ServiceLatitude = 41.7151;
        plumber.ServiceLongitude = 44.8271;
        plumber.TradeIds = [(int)TradeType.Plumber];

        var electrician = TestDataSeeder.CreateCraftsman();
        electrician.MapPresenceMode = MapPresenceMode.Static;
        electrician.ServiceLatitude = 41.7151;
        electrician.ServiceLongitude = 44.8271;
        electrician.TradeIds = [(int)TradeType.Electrician];

        db.Users.AddRange(plumber, electrician);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var plumbers = await sut.GetMapPinsAsync(trade: TradeType.Plumber);

        plumbers.Should().HaveCount(1);
        plumbers[0].Trades.Should().Contain(TradeType.Plumber);
    }

    [Fact]
    public async Task GetMapPinsAsync_VerifiedOnly_FiltersOutUnverified()
    {
        using var db = TestDbContextFactory.Create();
        var verified = TestDataSeeder.CreateCraftsman();
        verified.MapPresenceMode = MapPresenceMode.Static;
        verified.ServiceLatitude = 41.7151;
        verified.ServiceLongitude = 44.8271;
        verified.IsVerified = true;

        var unverified = TestDataSeeder.CreateCraftsman();
        unverified.MapPresenceMode = MapPresenceMode.Static;
        unverified.ServiceLatitude = 41.7151;
        unverified.ServiceLongitude = 44.8271;
        unverified.IsVerified = false;

        db.Users.AddRange(verified, unverified);
        await db.SaveChangesAsync();

        var sut = new CraftsmanService(db);
        var pins = await sut.GetMapPinsAsync(verifiedOnly: true);

        pins.Should().HaveCount(1);
        pins[0].IsVerified.Should().BeTrue();
    }
}
