using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class ReviewsControllerExtendedTests
{
    private readonly Mock<IReviewService> _reviewServiceMock;
    private readonly ReviewsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public ReviewsControllerExtendedTests()
    {
        _reviewServiceMock = new Mock<IReviewService>();
        _controller = new ReviewsController(_reviewServiceMock.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task GetReviews_ReturnsOkWithPaginatedList()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var reviews = new PaginatedResponse<ReviewDto>
        {
            Items =
            [
                new() { Id = Guid.NewGuid(), ReviewerName = "Alice", Rating = 5, Comment = "Great", CreatedAt = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), ReviewerName = "Bob", Rating = 4, Comment = "Good", CreatedAt = DateTime.UtcNow }
            ],
            TotalCount = 2,
            Page = 1,
            PageSize = 20
        };
        _reviewServiceMock
            .Setup(s => s.GetReviewsForCraftsmanAsync(craftsmanId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviews);

        // Act
        var result = await _controller.GetReviews(craftsmanId, 1, 20, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<PaginatedResponse<ReviewDto>>().Subject;
        returned.Items.Should().HaveCount(2);
        returned.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task GetReviews_CallsServiceWithCorrectCraftsmanId()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        _reviewServiceMock
            .Setup(s => s.GetReviewsForCraftsmanAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<ReviewDto>());

        // Act
        await _controller.GetReviews(craftsmanId, 1, 20, CancellationToken.None);

        // Assert
        _reviewServiceMock.Verify(
            s => s.GetReviewsForCraftsmanAsync(craftsmanId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetReviews_ForwardsPagingArgumentsToService()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        _reviewServiceMock
            .Setup(s => s.GetReviewsForCraftsmanAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<ReviewDto>());

        // Act
        await _controller.GetReviews(craftsmanId, 3, 50, CancellationToken.None);

        // Assert — a controller that dropped these would silently always serve page 1.
        _reviewServiceMock.Verify(
            s => s.GetReviewsForCraftsmanAsync(craftsmanId, 3, 50, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
