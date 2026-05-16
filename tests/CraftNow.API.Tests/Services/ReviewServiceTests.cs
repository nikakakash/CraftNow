using FluentAssertions;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

/// <summary>
/// Happy-path + field-persistence tests for <see cref="ReviewService"/>.
/// Every test seeds an Accepted booking between the reviewer and craftsman
/// — review authorization (H3) now requires concrete evidence of a working
/// relationship. Pure auth checks live in <see cref="ReviewServiceAuthorizationTests"/>.
/// </summary>
public class ReviewServiceTests
{
    /// <summary>
    /// Single-call test setup: customer + craftsman + an Accepted booking
    /// between them. Returns the ids and a ReviewService bound to the DB.
    /// The booking id is passed into the request by every test so the new
    /// authorization guard has something concrete to verify.
    /// </summary>
    private static async Task<(Data.ApplicationDbContext db, Guid customerId, Guid craftsmanId, Guid bookingId, ReviewService sut)>
        CreateSutWithBookingAsync()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(
            customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        return (db, customer.Id, craftsman.Id, booking.Id, new ReviewService(db));
    }

    [Fact]
    public async Task CreateReviewAsync_ValidRequest_SavesReview()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 5, Comment = "Excellent work!", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateReviewAsync_SetsReviewerId()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 4, Comment = "Good", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().ReviewerId.Should().Be(customerId);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsCraftsmanId()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 4, Comment = "Good", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().CraftsmanId.Should().Be(craftsmanId);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsRating()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 3, Comment = "Average", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().Rating.Should().Be(3);
    }

    [Fact]
    public async Task CreateReviewAsync_SetsComment()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest
        {
            Rating = 5,
            Comment = "Outstanding craftsmanship",
            BookingId = bookingId,
        };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().Comment.Should().Be("Outstanding craftsmanship");
    }

    [Fact]
    public async Task CreateReviewAsync_WithBookingId_LinksToBooking()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest
        {
            Rating = 5,
            Comment = "Great",
            BookingId = bookingId,
        };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().BookingId.Should().Be(bookingId);
    }

    [Fact]
    public async Task CreateReviewAsync_WithJobRequestId_LinksToJobRequest()
    {
        // Alternative authorization path — accepted bid on a JobRequest.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Accepted);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest
        {
            Rating = 4,
            Comment = "Nice job",
            JobRequestId = job.Id,
        };

        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        db.Reviews.Single().JobRequestId.Should().Be(job.Id);
    }

    [Fact]
    public async Task CreateReviewAsync_NullOptionalFields_Allowed()
    {
        // Rating + Comment nullable; BookingId still required to satisfy auth.
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest
        {
            Rating = 4,
            Comment = null,
            BookingId = bookingId,
            JobRequestId = null,
        };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        var review = db.Reviews.Single();
        review.Comment.Should().BeNull();
        review.JobRequestId.Should().BeNull();
        review.BookingId.Should().Be(bookingId);
    }

    [Fact]
    public async Task CreateReviewAsync_AssignsNewGuidId()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 5, Comment = "Perfect", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        db.Reviews.Single().Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateReviewAsync_SetsCreatedAt()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 5, Comment = "Great", BookingId = bookingId };
        var beforeCreate = DateTime.UtcNow;
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        var review = db.Reviews.Single();
        review.CreatedAt.Should().BeOnOrAfter(beforeCreate);
        review.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    // ── Duplicate review prevention ─────────────────────────────────────

    [Fact]
    public async Task CreateReviewAsync_DuplicateBookingReview_Throws()
    {
        var (db, customerId, craftsmanId, bookingId, sut) = await CreateSutWithBookingAsync();
        using var _ = db;

        var request = new CreateReviewRequest { Rating = 5, Comment = "First", BookingId = bookingId };
        await sut.CreateReviewAsync(customerId, craftsmanId, request);

        // Second review on same booking should fail
        var request2 = new CreateReviewRequest { Rating = 4, Comment = "Duplicate", BookingId = bookingId };
        var act = () => sut.CreateReviewAsync(customerId, craftsmanId, request2);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already reviewed*");
    }

    [Fact]
    public async Task CreateReviewAsync_DuplicateJobReview_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Accepted);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 5, Comment = "First", JobRequestId = job.Id };
        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        // Second review on same job should fail
        var request2 = new CreateReviewRequest { Rating = 3, Comment = "Duplicate", JobRequestId = job.Id };
        var act = () => sut.CreateReviewAsync(customer.Id, craftsman.Id, request2);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already reviewed*");
    }

    [Fact]
    public async Task CreateReviewAsync_DifferentBookings_Allowed()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking1 = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        var booking2 = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed);
        db.Bookings.AddRange(booking1, booking2);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        await sut.CreateReviewAsync(customer.Id, craftsman.Id,
            new CreateReviewRequest { Rating = 5, Comment = "First booking", BookingId = booking1.Id });
        await sut.CreateReviewAsync(customer.Id, craftsman.Id,
            new CreateReviewRequest { Rating = 4, Comment = "Second booking", BookingId = booking2.Id });

        db.Reviews.Should().HaveCount(2);
    }
}
