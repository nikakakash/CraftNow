using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class ReviewsControllerTests
{
    private readonly Mock<IReviewService> _reviewServiceMock;
    private readonly ReviewsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public ReviewsControllerTests()
    {
        _reviewServiceMock = new Mock<IReviewService>();
        _controller = new ReviewsController(_reviewServiceMock.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task CreateReview_Success_ReturnsOkWithMessage()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var request = new CreateReviewRequest { Rating = 5, Comment = "Excellent work!" };
        _reviewServiceMock.Setup(s => s.CreateReviewAsync(_userId, craftsmanId, request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.CreateReview(craftsmanId, request, CancellationToken.None);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateReview_ServiceThrows_ReturnsBadRequest()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var request = new CreateReviewRequest { Rating = 3, Comment = "Average" };
        _reviewServiceMock.Setup(s => s.CreateReviewAsync(_userId, craftsmanId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Cannot review this craftsman"));

        // Act
        var result = await _controller.CreateReview(craftsmanId, request, CancellationToken.None);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateReview_UsesUserIdFromClaims()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var request = new CreateReviewRequest { Rating = 4, Comment = "Good job" };
        _reviewServiceMock.Setup(s => s.CreateReviewAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CreateReviewRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _controller.CreateReview(craftsmanId, request, CancellationToken.None);

        // Assert
        _reviewServiceMock.Verify(s => s.CreateReviewAsync(_userId, craftsmanId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateReview_PassesCraftsmanIdFromRoute()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var request = new CreateReviewRequest { Rating = 5, Comment = "Great" };
        _reviewServiceMock.Setup(s => s.CreateReviewAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CreateReviewRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _controller.CreateReview(craftsmanId, request, CancellationToken.None);

        // Assert
        _reviewServiceMock.Verify(
            s => s.CreateReviewAsync(It.IsAny<Guid>(), craftsmanId, It.IsAny<CreateReviewRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
