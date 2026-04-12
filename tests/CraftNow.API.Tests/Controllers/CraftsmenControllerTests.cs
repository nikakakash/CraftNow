using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs;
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
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20))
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
            .Setup(s => s.GetCraftsmenAsync(trade, null, 1, 20))
            .ReturnsAsync(new PaginatedResponse<CraftsmanProfileDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        await _controller.GetCraftsmen(trade, null, 1, 20);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(trade, null, 1, 20), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_NullTrade_PassesNullToService()
    {
        // Arrange
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20))
            .ReturnsAsync(new PaginatedResponse<CraftsmanProfileDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        await _controller.GetCraftsmen(null, null, 1, 20);

        // Assert
        _craftsmanServiceMock.Verify(s => s.GetCraftsmenAsync(null, null, 1, 20), Times.Once);
    }

    [Fact]
    public async Task GetCraftsmen_EmptyList_ReturnsOkWithEmptyList()
    {
        // Arrange
        _craftsmanServiceMock
            .Setup(s => s.GetCraftsmenAsync(null, null, 1, 20))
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
