using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class FavoritesControllerTests
{
    private readonly Mock<IFavoriteService> _favoriteService;
    private readonly FavoritesController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public FavoritesControllerTests()
    {
        _favoriteService = new Mock<IFavoriteService>();
        _controller = new FavoritesController(_favoriteService.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task ToggleFavorite_Success_ReturnsOk()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        _favoriteService.Setup(s => s.ToggleFavoriteAsync(_userId, craftsmanId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var result = await _controller.ToggleFavorite(craftsmanId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task GetFavorites_ReturnsOkWithList()
    {
        // Arrange
        var favorites = new List<CraftsmanProfileDto>
        {
            new() { Id = Guid.NewGuid(), FullName = "John Craftsman" },
            new() { Id = Guid.NewGuid(), FullName = "Jane Craftsman" }
        };
        _favoriteService.Setup(s => s.GetFavoritesAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(favorites);

        // Act
        var result = await _controller.GetFavorites();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<List<CraftsmanProfileDto>>().Subject;
        returned.Should().HaveCount(2);
    }

    [Fact]
    public async Task ToggleFavorite_UsesUserIdFromClaims()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        _favoriteService.Setup(s => s.ToggleFavoriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        await _controller.ToggleFavorite(craftsmanId);

        // Assert
        _favoriteService.Verify(s => s.ToggleFavoriteAsync(_userId, craftsmanId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
