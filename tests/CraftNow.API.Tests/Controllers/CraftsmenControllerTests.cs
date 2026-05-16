using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class CraftsmenControllerTests
{
    private readonly Mock<ICraftsmanService> _craftsmanServiceMock;
    private readonly CraftsmenController _controller;

    public CraftsmenControllerTests()
    {
        _craftsmanServiceMock = new Mock<ICraftsmanService>();
        _controller = new CraftsmenController(_craftsmanServiceMock.Object);
    }

    [Fact]
    public async Task GetCraftsmen_ReturnsOkWithList()
    {
        // Arrange
        var craftsmen = new PaginatedResponse<CraftsmanProfileDto>
        {
            Items = new List<CraftsmanProfileDto>
            {
                new() { Id = Guid.NewGuid(), FullName = "Craftsman A" },
                new() { Id = Guid.NewGuid(), FullName = "Craftsman B" }
            },
            TotalCount = 2,
            Page = 1,
            PageSize = 20
        };
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(craftsmen);

        // Act
        var result = await _controller.GetCraftsmen(null, null, 1, 20);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<PaginatedResponse<CraftsmanProfileDto>>().Subject;
        returned.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCraftsmen_WithTradeFilter_PassesTradeToService()
    {
        // Arrange
        var trade = TradeType.Plumber;
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(trade, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<CraftsmanProfileDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        await _controller.GetCraftsmen(trade, null, 1, 20);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(trade, null, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_NullTrade_PassesNullToService()
    {
        // Arrange
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<CraftsmanProfileDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        await _controller.GetCraftsmen(null, null, 1, 20);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(null, null, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_EmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<CraftsmanProfileDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        var result = await _controller.GetCraftsmen(null, null, 1, 20);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<PaginatedResponse<CraftsmanProfileDto>>().Subject;
        returned.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCraftsman_Found_ReturnsOkWithDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var craftsman = new CraftsmanProfileDto { Id = id, FullName = "Test Craftsman" };
        _craftsmanServiceMock.Setup(s => s.GetCraftsmanByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(craftsman);

        // Act
        var result = await _controller.GetCraftsman(id);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(craftsman);
    }

    [Fact]
    public async Task GetCraftsman_NotFound_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _craftsmanServiceMock.Setup(s => s.GetCraftsmanByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CraftsmanProfileDto?)null);

        // Act
        var result = await _controller.GetCraftsman(id);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    // =============================================================
    // Map + presence endpoints
    // Below tests use the real CraftsmanService against InMemory EF —
    // state-mutation behaviour is simpler to verify end-to-end than
    // through a mock with Verify() assertions.
    // =============================================================

    private static CraftsmenController CreateRealController(Data.ApplicationDbContext db, Guid? asUserId = null)
    {
        var service = new CraftsmanService(db);
        var controller = new CraftsmenController(service);
        if (asUserId.HasValue) ControllerTestHelper.SetUserClaims(controller, asUserId.Value);
        return controller;
    }

    // ----- GET /map -----

    [Fact]
    public async Task GetMapPins_ReturnsOnlyOptedInCraftsmen()
    {
        using var db = TestDbContextFactory.Create();
        var optedIn = TestDataSeeder.CreateCraftsman();
        optedIn.MapPresenceMode = MapPresenceMode.Static;
        optedIn.ServiceLatitude = 41.7151;
        optedIn.ServiceLongitude = 44.8271;

        var optedOut = TestDataSeeder.CreateCraftsman();
        optedOut.MapPresenceMode = MapPresenceMode.Off;
        optedOut.ServiceLatitude = 41.7151;
        optedOut.ServiceLongitude = 44.8271;

        db.Users.AddRange(optedIn, optedOut);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db);
        var result = await controller.GetMapPins(trade: null);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var pins = ok.Value.Should().BeAssignableTo<List<CraftsmanMapPinDto>>().Subject;
        pins.Should().HaveCount(1);
        pins[0].Id.Should().Be(optedIn.Id);
    }

    // ----- POST /me/presence -----

    [Fact]
    public async Task UpdatePresence_LiveModeCraftsman_Returns204AndPersists()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.MapPresenceMode = MapPresenceMode.Live;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db, craftsman.Id);
        var result = await controller.UpdatePresence(new UpdatePresenceRequest
        {
            Latitude = 41.7200,
            Longitude = 44.8400,
        });

        result.Should().BeOfType<NoContentResult>();

        var saved = await db.Users.FindAsync(craftsman.Id);
        saved!.CurrentLatitude.Should().Be(41.7200);
        saved.CurrentLongitude.Should().Be(44.8400);
        saved.OnlineUntil.Should().BeAfter(DateTime.UtcNow);
        saved.OnlineUntil.Should().BeBefore(DateTime.UtcNow.AddMinutes(16)); // ~15 min TTL
    }

    [Fact]
    public async Task UpdatePresence_StaticModeCraftsman_Returns403()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.MapPresenceMode = MapPresenceMode.Static; // not Live
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db, craftsman.Id);
        var result = await controller.UpdatePresence(new UpdatePresenceRequest
        {
            Latitude = 41.72, Longitude = 44.84,
        });

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdatePresence_OffModeCraftsman_Returns403()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.MapPresenceMode = MapPresenceMode.Off;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db, craftsman.Id);
        var result = await controller.UpdatePresence(new UpdatePresenceRequest
        {
            Latitude = 41.72, Longitude = 44.84,
        });

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdatePresence_UserNotFound_Returns404()
    {
        using var db = TestDbContextFactory.Create();
        var controller = CreateRealController(db, Guid.NewGuid());
        var result = await controller.UpdatePresence(new UpdatePresenceRequest
        {
            Latitude = 41.72, Longitude = 44.84,
        });

        result.Should().BeOfType<NotFoundResult>();
    }

    // ----- POST /me/presence/offline -----

    [Fact]
    public async Task GoOffline_ClearsOnlineUntil()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.MapPresenceMode = MapPresenceMode.Live;
        craftsman.OnlineUntil = DateTime.UtcNow.AddMinutes(10);
        craftsman.CurrentLatitude = 41.72;
        craftsman.CurrentLongitude = 44.84;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db, craftsman.Id);
        var result = await controller.GoOffline();

        result.Should().BeOfType<NoContentResult>();
        var saved = await db.Users.FindAsync(craftsman.Id);
        saved!.OnlineUntil.Should().BeNull();
        // Coord stays — not sensitive once TTL passed; saves a write on re-go-online.
        saved.CurrentLatitude.Should().Be(41.72);
    }

    [Fact]
    public async Task GoOffline_WhenAlreadyOffline_IsIdempotent()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.MapPresenceMode = MapPresenceMode.Live;
        craftsman.OnlineUntil = null;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateRealController(db, craftsman.Id);
        var result = await controller.GoOffline();

        result.Should().BeOfType<NoContentResult>();
    }
}
