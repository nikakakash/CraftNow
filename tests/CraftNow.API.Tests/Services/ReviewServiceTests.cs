using FluentAssertions;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class ReviewServiceTests
{
    [Fact]
    public async Task CreateReviewAsync_ValidRequest_SavesReview()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest
        {
            Rating = 5,
            Comment = "Excellent work!"
        };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        db.Reviews.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateReviewAsync_SetsReviewerId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 4, Comment = "Good" };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.ReviewerId.Should().Be(customer.Id);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsCraftsmanId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 4, Comment = "Good" };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.CraftsmanId.Should().Be(craftsman.Id);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsRating()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 3, Comment = "Average" };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.Rating.Should().Be(3);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsComment()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 5, Comment = "Outstanding craftsmanship" };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.Comment.Should().Be("Outstanding craftsmanship");
    }

    [Fact]
    public async Task CreateReviewAsync_WithBookingId_LinksToBooking()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest
        {
            Rating = 5,
            Comment = "Great",
            BookingId = booking.Id
        };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.BookingId.Should().Be(booking.Id);
    }

    [Fact]
    public async Task CreateReviewAsync_WithJobRequestId_LinksToJobRequest()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest
        {
            Rating = 4,
            Comment = "Nice job",
            JobRequestId = job.Id
        };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.JobRequestId.Should().Be(job.Id);
    }

    [Fact]
    public async Task CreateReviewAsync_NullOptionalFields_Allowed()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest
        {
            Rating = 4,
            Comment = null,
            BookingId = null,
            JobRequestId = null
        };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.Comment.Should().BeNull();
        review.BookingId.Should().BeNull();
        review.JobRequestId.Should().BeNull();
    }

    [Fact]
    public async Task CreateReviewAsync_AssignsNewGuidId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 5, Comment = "Perfect" };

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateReviewAsync_SetsCreatedAt()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        var request = new CreateReviewRequest { Rating = 5, Comment = "Great" };
        var beforeCreate = DateTime.UtcNow;

        // Act
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Assert
        var review = db.Reviews.Single();
        review.CreatedAt.Should().BeOnOrAfter(beforeCreate);
        review.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
