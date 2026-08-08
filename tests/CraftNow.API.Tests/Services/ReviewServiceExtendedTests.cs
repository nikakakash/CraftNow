using FluentAssertions;
using CraftNow.API.Models.Entities;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class ReviewServiceExtendedTests
{
    // 1
    [Fact]
    public async Task GetReviewsForCraftsmanAsync_NoReviews_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Act
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id);

        // Assert
        result.Items.Should().BeEmpty();
    }

    // 2
    [Fact]
    public async Task GetReviewsForCraftsmanAsync_HasReviews_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer1 = TestDataSeeder.CreateCustomer(firstName: "Alice", lastName: "A");
        var customer2 = TestDataSeeder.CreateCustomer(firstName: "Bob", lastName: "B");
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer1, customer2, craftsman);

        var review1 = TestDataSeeder.CreateReview(customer1.Id, craftsman.Id, rating: 5);
        var review2 = TestDataSeeder.CreateReview(customer2.Id, craftsman.Id, rating: 4);
        db.Reviews.AddRange(review1, review2);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Act
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    // 3
    [Fact]
    public async Task GetReviewsForCraftsmanAsync_ReturnsCorrectFields()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer(firstName: "Alice", lastName: "Smith");
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        var review = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 4);
        review.Comment = "Excellent work!";
        db.Reviews.Add(review);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Act
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id);

        // Assert
        result.Items.Should().ContainSingle();
        var dto = result.Items[0];
        dto.Id.Should().Be(review.Id);
        dto.ReviewerName.Should().Be("Alice Smith");
        dto.Rating.Should().Be(4);
        dto.Comment.Should().Be("Excellent work!");
    }

    // 4
    [Fact]
    public async Task GetReviewsForCraftsmanAsync_OrderedByCreatedAtDescending()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        var olderReview = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3);
        olderReview.CreatedAt = DateTime.UtcNow.AddDays(-5);
        olderReview.Comment = "Older review";

        var newerReview = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5);
        newerReview.CreatedAt = DateTime.UtcNow;
        newerReview.Comment = "Newer review";

        db.Reviews.AddRange(olderReview, newerReview);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Act
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items[0].Comment.Should().Be("Newer review");
        result.Items[1].Comment.Should().Be("Older review");
    }

    // 5
    [Fact]
    public async Task GetReviewsForCraftsmanAsync_OnlyReturnsCraftsmanReviews()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman1 = TestDataSeeder.CreateCraftsman(firstName: "Bob", lastName: "A", phone: "+995591111111");
        var craftsman2 = TestDataSeeder.CreateCraftsman(firstName: "Jane", lastName: "B", phone: "+995592222222");
        db.Users.AddRange(customer, craftsman1, craftsman2);

        var reviewForCraftsman1 = TestDataSeeder.CreateReview(customer.Id, craftsman1.Id, rating: 5);
        var reviewForCraftsman2 = TestDataSeeder.CreateReview(customer.Id, craftsman2.Id, rating: 3);
        db.Reviews.AddRange(reviewForCraftsman1, reviewForCraftsman2);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Act
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman1.Id);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Rating.Should().Be(5);
    }

    [Fact]
    public async Task GetReviewsForCraftsmanAsync_SecondPage_ReturnsNextSliceAndFullTotal()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        var start = DateTime.UtcNow.AddDays(-1);
        for (var i = 0; i < 25; i++)
        {
            var review = TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5);
            review.Comment = $"review {i}";
            review.CreatedAt = start.AddMinutes(i);
            db.Reviews.Add(review);
        }
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var page2 = await sut.GetReviewsForCraftsmanAsync(craftsman.Id, page: 2, pageSize: 20);

        page2.Items.Should().HaveCount(5);
        // TotalCount is the full set, not the page — the client needs it to know
        // whether a "load more" button belongs on screen.
        page2.TotalCount.Should().Be(25);
        page2.Page.Should().Be(2);
    }

    [Fact]
    public async Task GetReviewsForCraftsmanAsync_OversizedPageSize_IsClamped()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id, page: 1, pageSize: 5000);

        result.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task GetReviewsForCraftsmanAsync_PageBelowOne_IsClampedToFirstPage()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // Negative page would otherwise produce a negative Skip() and throw.
        var result = await sut.GetReviewsForCraftsmanAsync(craftsman.Id, page: -3);

        result.Page.Should().Be(1);
    }
}
