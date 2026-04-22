using FluentAssertions;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

/// <summary>
/// H3 — review authorization. Before this pass, any authenticated user could
/// POST a review for any craftsman, regardless of whether they'd ever worked
/// with them. These tests lock the contract: a review is only acceptable if
/// the reviewer has concrete evidence of a relationship — either a booking
/// they're the customer on (any live status), or a JobRequest they posted
/// where the craftsman's bid was accepted.
///
/// Per the owner's call (lenient variant): an accepted bid is enough; the
/// work doesn't need to be explicitly marked Completed. This matches the
/// reality that many jobs complete without an explicit status update, and
/// customers should still be able to leave feedback.
/// </summary>
public class ReviewServiceAuthorizationTests
{
    [Fact]
    public async Task CreateReviewAsync_NoBookingOrJobReference_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new ReviewService(db);

        // No BookingId, no JobRequestId — no proof of relationship.
        var request = new CreateReviewRequest { Rating = 5, Comment = "Fake!" };

        var act = () => sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*booking*");
        db.Reviews.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateReviewAsync_BookingNotOwnedByReviewer_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customerA = TestDataSeeder.CreateCustomer();
        var customerB = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customerA, customerB, craftsman);
        await db.SaveChangesAsync();

        // Booking belongs to customerB, but customerA is trying to review with its id.
        var booking = TestDataSeeder.CreateBooking(customerB.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 1, BookingId = booking.Id };

        var act = () => sut.CreateReviewAsync(customerA.Id, craftsman.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task CreateReviewAsync_BookingForDifferentCraftsman_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsmanA = TestDataSeeder.CreateCraftsman(phone: "+995592111111");
        var craftsmanB = TestDataSeeder.CreateCraftsman(phone: "+995592222222");
        db.Users.AddRange(customer, craftsmanA, craftsmanB);
        await db.SaveChangesAsync();

        // Booking was with craftsmanA; customer tries to review craftsmanB using the same booking.
        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsmanA.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 1, BookingId = booking.Id };

        var act = () => sut.CreateReviewAsync(customer.Id, craftsmanB.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task CreateReviewAsync_AcceptedBookingByReviewer_Succeeds()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest
        {
            Rating = 5,
            Comment = "Fast and tidy",
            BookingId = booking.Id,
        };

        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        db.Reviews.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateReviewAsync_PendingBooking_Throws()
    {
        // Even a Pending booking shouldn't unlock review — the craftsman
        // hasn't accepted, so there's no work to judge yet.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 5, BookingId = booking.Id };

        var act = () => sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task CreateReviewAsync_AcceptedBidOnOwnedJob_Succeeds()
    {
        // Lenient rule (owner's choice): accepted bid is enough — the job
        // doesn't need to be explicitly Completed for the customer to review.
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
            Comment = "Job went well",
            JobRequestId = job.Id,
        };

        await sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        db.Reviews.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateReviewAsync_JobWithPendingBidOnly_Throws()
    {
        // Bid exists but is still Pending — craftsman hasn't been hired.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Pending);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 5, JobRequestId = job.Id };

        var act = () => sut.CreateReviewAsync(customer.Id, craftsman.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task CreateReviewAsync_JobByDifferentCustomer_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customerA = TestDataSeeder.CreateCustomer();
        var customerB = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customerA, customerB, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customerB.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Accepted);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new ReviewService(db);
        var request = new CreateReviewRequest { Rating = 5, JobRequestId = job.Id };

        // Customer A tries to review using customer B's job.
        var act = () => sut.CreateReviewAsync(customerA.Id, craftsman.Id, request);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
