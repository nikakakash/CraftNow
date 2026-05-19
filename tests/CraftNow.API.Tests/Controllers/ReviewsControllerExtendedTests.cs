using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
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
    public async Task GetReviews_ReturnsOkWithList()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        var reviews = new List<ReviewDto>
        {
            new() { Id = Guid.NewGuid(), ReviewerName = "Alice", Rating = 5, Comment = "Great", CreatedAt = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), ReviewerName = "Bob", Rating = 4, Comment = "Good", CreatedAt = DateTime.UtcNow }
        };
        _reviewServiceMock.Setup(s => s.GetReviewsForCraftsmanAsync(craftsmanId, It.IsAny<CancellationToken>())).ReturnsAsync(reviews);

        // Act
        var result = await _controller.GetReviews(craftsmanId, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<List<ReviewDto>>().Subject;
        returned.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetReviews_CallsServiceWithCorrectCraftsmanId()
    {
        // Arrange
        var craftsmanId = Guid.NewGuid();
        _reviewServiceMock.Setup(s => s.GetReviewsForCraftsmanAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ReviewDto>());

        // Act
        await _controller.GetReviews(craftsmanId, CancellationToken.None);

        // Assert
        _reviewServiceMock.Verify(s => s.GetReviewsForCraftsmanAsync(craftsmanId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
