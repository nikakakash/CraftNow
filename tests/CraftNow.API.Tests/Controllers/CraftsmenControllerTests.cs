using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;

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
        var craftsmen = new List<CraftsmanProfileDto>
        {
            new() { Id = Guid.NewGuid(), FullName = "Craftsman A" },
            new() { Id = Guid.NewGuid(), FullName = "Craftsman B" }
        };
        _craftsmanServiceMock.Setup(s => s.GetCraftsmenAsync(null)).ReturnsAsync(craftsmen);

        // Act
        var result = await _controller.GetCraftsmen(null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedList = okResult.Value.Should().BeAssignableTo<List<CraftsmanProfileDto>>().Subject;
        returnedList.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCraftsmen_WithTradeFilter_PassesTradeToService()
    {
        // Arrange
        var trade = TradeType.Plumber;
        _craftsmanServiceMock.Setup(s => s.GetCraftsmenAsync(trade))
            .ReturnsAsync(new List<CraftsmanProfileDto>());

        // Act
        await _controller.GetCraftsmen(trade);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(trade), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_NullTrade_PassesNullToService()
    {
        // Arrange
        _craftsmanServiceMock.Setup(s => s.GetCraftsmenAsync(null))
            .ReturnsAsync(new List<CraftsmanProfileDto>());

        // Act
        await _controller.GetCraftsmen(null);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(null), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_EmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _craftsmanServiceMock.Setup(s => s.GetCraftsmenAsync(null))
            .ReturnsAsync(new List<CraftsmanProfileDto>());

        // Act
        var result = await _controller.GetCraftsmen(null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedList = okResult.Value.Should().BeAssignableTo<List<CraftsmanProfileDto>>().Subject;
        returnedList.Should().BeEmpty();
    }

    [Fact]
    public async Task GetCraftsman_Found_ReturnsOkWithDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var craftsman = new CraftsmanProfileDto { Id = id, FullName = "Test Craftsman" };
        _craftsmanServiceMock.Setup(s => s.GetCraftsmanByIdAsync(id)).ReturnsAsync(craftsman);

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
        _craftsmanServiceMock.Setup(s => s.GetCraftsmanByIdAsync(id))
            .ReturnsAsync((CraftsmanProfileDto?)null);

        // Act
        var result = await _controller.GetCraftsman(id);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }
}
