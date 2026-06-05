using Xunit;
using FluentAssertions;
using Moq;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Hubs;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class AdminControllerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IMessageService> _messageService;
    private readonly Mock<IHubContext<ChatHub>> _hubContext;

    public AdminControllerTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object, null, null, null, null, null, null, null, null);
        _messageService = new Mock<IMessageService>();
        _messageService
            .Setup(m => m.SendMessageAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MessageDto { Id = Guid.NewGuid(), Content = "test", CreatedAt = DateTime.UtcNow });
        _hubContext = new Mock<IHubContext<ChatHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockClient = new Mock<ISingleClientProxy>();
        mockClients.Setup(c => c.User(It.IsAny<string>())).Returns(mockClient.Object);
        _hubContext.Setup(h => h.Clients).Returns(mockClients.Object);
    }

    private AdminController CreateController(Data.ApplicationDbContext db)
    {
        return new AdminController(
            db,
            _userManager.Object,
            new AdminService(db),
            _messageService.Object,
            _hubContext.Object,
            TestDoubles.NoOpRefreshTokens(),
            new Microsoft.Extensions.Caching.Memory.MemoryCache(
                new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()),
            Mock.Of<IAuditLogger>(),
            TestDoubles.NoOpCreditService(),
            TestDoubles.NoOpNotifications());
    }

    // ===== STATS =====

    [Fact]
    public async Task GetStats_ReturnsCorrectCounts()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id));
        await db.SaveChangesAsync();

        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = ok.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.TotalUsers.Should().Be(2);
        stats.TotalBookings.Should().Be(1);
    }


    [Fact]
    public async Task GetStats_EmptyDatabase_ReturnsZeroCounts()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = ok.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.TotalUsers.Should().Be(0);
        stats.TotalCraftsmen.Should().Be(0);
        stats.TotalCustomers.Should().Be(0);
        stats.TotalBookings.Should().Be(0);
        stats.TotalJobs.Should().Be(0);
        stats.TotalReviews.Should().Be(0);
        stats.TotalBids.Should().Be(0);
        stats.PendingBookings.Should().Be(0);
        stats.OpenJobs.Should().Be(0);
        stats.CompletedBookings.Should().Be(0);
        stats.CompletedJobs.Should().Be(0);
        stats.BookingsByStatus.Should().BeEmpty();
        stats.JobsByTrade.Should().BeEmpty();
        stats.RecentUsers.Should().BeEmpty();
    }


    // ===== ANALYTICS =====

    [Fact]
    public async Task GetAnalytics_EmptyDb_ReturnsFilledBuckets()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        var result = await controller.GetAnalytics(days: 7);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var dto = ok.Value.Should().BeOfType<AnalyticsDto>().Subject;
        dto.Days.Should().Be(7);
        dto.BookingsPerDay.Should().HaveCount(7);
        dto.JobsPerDay.Should().HaveCount(7);
        dto.SignupsPerDay.Should().HaveCount(7);
        dto.BookingsPerDay.Should().OnlyContain(b => b.Count == 0);
        dto.TopCraftsmen.Should().BeEmpty();
        dto.BookingsByTrade.Should().BeEmpty();
        dto.GrossPaidValue.Should().Be(0m);
        dto.GrossBookingValue.Should().Be(0m);
    }

    [Fact]
    public async Task GetAnalytics_WithData_CountsCompletedAndTrades()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetAnalytics(days: 30);

        var dto = (result.Result as OkObjectResult)!.Value as AnalyticsDto;
        dto.Should().NotBeNull();
        dto!.TopCraftsmen.Should().ContainSingle()
            .Which.CompletedBookings.Should().Be(2);
        dto.BookingsByTrade.Should().ContainSingle()
            .Which.Count.Should().Be(3);
    }

    [Fact]
    public async Task GetAnalytics_ClampsDaysBelow1()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        var result = await controller.GetAnalytics(days: 0);

        var dto = (result.Result as OkObjectResult)!.Value as AnalyticsDto;
        dto!.Days.Should().Be(1);
        dto.BookingsPerDay.Should().HaveCount(1);
    }

    // ===== CRM =====

    [Fact]
    public async Task GetCustomerCrm_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        var result = await controller.GetCustomerCrm(Guid.NewGuid());

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetCustomerCrm_AggregatesBookingsJobsReviews()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending));
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetCustomerCrm(customer.Id);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var crm = ok.Value.Should().BeOfType<CustomerCrmDto>().Subject;
        crm.TotalBookings.Should().Be(2);
        crm.CompletedBookings.Should().Be(1);
        crm.TotalJobRequests.Should().Be(1);
        crm.ReviewsLeft.Should().Be(1);
        crm.Currency.Should().Be("GEL");
        crm.LastBookingAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetUsers_ReturnsAllUsers()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUsers(null, null, 1, 10);

        // Assert
        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var users = ok.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        users.Items.Should().HaveCount(2);
        users.Items.Select(u => u.Id).Should().BeEquivalentTo(new[] { customer.Id, craftsman.Id });
        users.TotalCount.Should().Be(2);
        users.Page.Should().Be(1);
        users.PageSize.Should().Be(10);
    }

    // ===== VERIFICATION SYNC =====

    [Fact]
    public async Task UpdateUser_SetIsVerifiedTrue_SyncsVerificationStatusToApproved()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = false;
        craftsman.VerificationStatus = VerificationStatus.None;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var adminId = Guid.NewGuid();
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        // Act
        var result = await controller.UpdateUser(craftsman.Id, new AdminUpdateUserRequest { IsVerified = true }, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Users.FindAsync(craftsman.Id);
        updated!.IsVerified.Should().BeTrue();
        updated.VerificationStatus.Should().Be(VerificationStatus.Approved);
        updated.VerificationDeniedReason.Should().BeNull();
    }

    [Fact]
    public async Task UpdateUser_SetIsVerifiedFalse_SyncsVerificationStatusToNone()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = true;
        craftsman.VerificationStatus = VerificationStatus.Approved;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var adminId = Guid.NewGuid();
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        // Act
        var result = await controller.UpdateUser(craftsman.Id, new AdminUpdateUserRequest { IsVerified = false }, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Users.FindAsync(craftsman.Id);
        updated!.IsVerified.Should().BeFalse();
        updated.VerificationStatus.Should().Be(VerificationStatus.None);
    }

    [Fact]
    public async Task UpdateUser_RevokeVerifiedUser_ClearsVerificationDeniedReason()
    {
        // Arrange
        var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = true;
        craftsman.VerificationStatus = VerificationStatus.Approved;
        craftsman.VerificationDeniedReason = "old reason from a previous denial";
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var adminId = Guid.NewGuid();
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        // Act
        var result = await controller.UpdateUser(craftsman.Id, new AdminUpdateUserRequest { IsVerified = false }, CancellationToken.None);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Users.FindAsync(craftsman.Id);
        updated!.IsVerified.Should().BeFalse();
        updated.VerificationStatus.Should().Be(VerificationStatus.None);
        updated.VerificationDeniedReason.Should().BeNull();
    }

    // ===== Self-delete/purge protection (Phase 1C) =====

    [Fact]
    public async Task DeleteUser_SelfDelete_ReturnsBadRequest()
    {
        var db = TestDbContextFactory.Create();
        var admin = TestDataSeeder.CreateCustomer();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, admin.Id, "Admin");

        var result = await controller.DeleteUser(admin.Id, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task PurgeUser_SelfPurge_ReturnsBadRequest()
    {
        var db = TestDbContextFactory.Create();
        var admin = TestDataSeeder.CreateCustomer();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, admin.Id, "Admin");

        var result = await controller.PurgeUser(admin.Id, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // Note: DeleteUser_OtherUser happy path not testable on InMemory
    // because DeleteUser uses ExecuteUpdateAsync internally.

    // ===== JOBS — CraftsmanName projection =====

    [Fact]
    public async Task GetJobs_ReturnsJobWithCraftsmanName_WhenBidAccepted()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman(firstName: "Giorgi", lastName: "Beridze");
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Accepted));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetJobs(null, null, null, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminJobDto>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items[0].CraftsmanName.Should().Be("Giorgi Beridze");
    }

    [Fact]
    public async Task GetJobs_CraftsmanNameNull_WhenNoBidAccepted()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetJobs(null, null, null, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminJobDto>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items[0].CraftsmanName.Should().BeNull();
    }

    [Fact]
    public async Task GetJobs_CraftsmanNameNull_WhenBidsPendingOnly()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Pending));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetJobs(null, null, null, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminJobDto>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items[0].CraftsmanName.Should().BeNull();
    }

    // ===== SORTING =====

    [Fact]
    public async Task GetBookings_SortByCreatedAtAsc_ReturnsOldestFirst()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var older = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        older.CreatedAt = DateTime.UtcNow.AddDays(-5);
        var newer = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        newer.CreatedAt = DateTime.UtcNow.AddDays(-1);
        db.Bookings.AddRange(older, newer);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetBookings(null, null, "createdAt", "asc", null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminBookingDto>>().Subject;
        response.Items.Should().HaveCount(2);
        response.Items[0].CreatedAt.Should().BeBefore(response.Items[1].CreatedAt);
    }

    [Fact]
    public async Task GetBookings_DateRangeFilter_ExcludesOutOfRange()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var inRange = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        inRange.CreatedAt = new DateTime(2025, 3, 15, 12, 0, 0, DateTimeKind.Utc);
        var outOfRange = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        outOfRange.CreatedAt = new DateTime(2025, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        db.Bookings.AddRange(inRange, outOfRange);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetBookings(null, null, null, null,
            new DateTime(2025, 3, 1), new DateTime(2025, 3, 31), 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminBookingDto>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items[0].Id.Should().Be(inRange.Id);
    }

    [Fact]
    public async Task GetJobs_SortByBudgetDesc_ReturnsHighestFirst()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var cheap = TestDataSeeder.CreateJobRequest(customer.Id);
        cheap.Budget = 50m;
        var expensive = TestDataSeeder.CreateJobRequest(customer.Id);
        expensive.Budget = 500m;
        db.JobRequests.AddRange(cheap, expensive);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetJobs(null, null, null, "budget", "desc", null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminJobDto>>().Subject;
        response.Items.Should().HaveCount(2);
        response.Items[0].Budget.Should().Be(500m);
        response.Items[1].Budget.Should().Be(50m);
    }

    // ===== REVIEWS FILTERING =====

    [Fact]
    public async Task GetReviews_MinRating_FiltersCorrectly()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 2));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 4));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetReviews(null, 4, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminReviewDto>>().Subject;
        response.Items.Should().HaveCount(2);
        response.Items.Should().OnlyContain(r => r.Rating >= 4);
    }

    [Fact]
    public async Task GetReviews_SortByRatingAsc_ReturnsLowestFirst()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 1));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetReviews(null, null, "rating", "asc", null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminReviewDto>>().Subject;
        response.Items.Should().HaveCount(3);
        response.Items[0].Rating.Should().Be(1);
        response.Items[1].Rating.Should().Be(3);
        response.Items[2].Rating.Should().Be(5);
    }

    // ===== EXPANDED DETAIL FIELDS =====

    [Fact]
    public async Task GetBookings_ReturnsDetailFields()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        customer.PhoneNumber = "+995591111111";
        var craftsman = TestDataSeeder.CreateCraftsman(phone: "+995592222222");
        db.Users.AddRange(customer, craftsman);
        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        booking.ContactPhone = "+995593333333";
        booking.ImageUrls = ["https://example.com/img1.jpg", "https://example.com/img2.jpg"];
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetBookings(null, null, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminBookingDto>>().Subject;
        var item = response.Items.Should().ContainSingle().Subject;
        item.ContactPhone.Should().Be("+995593333333");
        item.CustomerPhone.Should().Be("+995591111111");
        item.CraftsmanPhone.Should().Be("+995592222222");
        item.ImageUrls.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetJobs_ReturnsBidsList()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman1 = TestDataSeeder.CreateCraftsman(firstName: "Gio", lastName: "A");
        var craftsman2 = TestDataSeeder.CreateCraftsman(firstName: "Nino", lastName: "B");
        db.Users.AddRange(customer, craftsman1, craftsman2);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsman1.Id, status: BidStatus.Accepted));
        db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsman2.Id, status: BidStatus.Pending));
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetJobs(null, null, null, null, null, null, null, 1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminJobDto>>().Subject;
        var item = response.Items.Should().ContainSingle().Subject;
        item.Bids.Should().HaveCount(2);
        item.Bids.Should().Contain(b => b.CraftsmanName == "Gio A" && b.Status == "Accepted");
        item.Bids.Should().Contain(b => b.CraftsmanName == "Nino B" && b.Status == "Pending");
        item.Urgency.Should().Be("Flexible");
    }

    // ===== PURGE USER =====

    [Fact]
    public async Task PurgeUser_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.PurgeUser(Guid.NewGuid(), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task PurgeUser_HappyPath_RemovesUserAndRelatedData()
    {
        var db = TestDbContextFactory.Create();
        var adminId = Guid.NewGuid();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        var review = TestDataSeeder.CreateReview(customer.Id, craftsman.Id);
        db.Reviews.Add(review);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        var result = await controller.PurgeUser(customer.Id, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == customer.Id)).Should().BeFalse();
        (await db.Bookings.IgnoreQueryFilters().AnyAsync(b => b.CustomerId == customer.Id)).Should().BeFalse();
        (await db.Reviews.IgnoreQueryFilters().AnyAsync(r => r.ReviewerId == customer.Id)).Should().BeFalse();
        (await db.JobRequests.IgnoreQueryFilters().AnyAsync(j => j.CustomerId == customer.Id)).Should().BeFalse();
    }

    // ===== DELETE JOB =====

    [Fact]
    public async Task DeleteJob_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.DeleteJob(Guid.NewGuid(), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteJob_HappyPath_SoftDeletesJobAndRemovesBids()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.DeleteJob(job.Id, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        var deleted = await db.JobRequests.IgnoreQueryFilters().FirstAsync(j => j.Id == job.Id);
        deleted.IsDeleted.Should().BeTrue();
        deleted.DeletedAt.Should().NotBeNull();
        (await db.Bids.AnyAsync(b => b.JobRequestId == job.Id)).Should().BeFalse();
    }

    // ===== DELETE REVIEW =====

    [Fact]
    public async Task DeleteReview_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.DeleteReview(Guid.NewGuid(), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteReview_HappyPath_SoftDeletesReview()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var review = TestDataSeeder.CreateReview(customer.Id, craftsman.Id);
        db.Reviews.Add(review);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.DeleteReview(review.Id, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        var deleted = await db.Reviews.IgnoreQueryFilters().FirstAsync(r => r.Id == review.Id);
        deleted.IsDeleted.Should().BeTrue();
        deleted.DeletedAt.Should().NotBeNull();
    }

    // ===== UPDATE BOOKING STATUS =====

    [Fact]
    public async Task UpdateBookingStatus_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.UpdateBookingStatus(
            Guid.NewGuid(),
            new UpdateBookingStatusRequest { Status = BookingStatus.Accepted },
            CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateBookingStatus_ValidTransition_UpdatesStatus()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.UpdateBookingStatus(
            booking.Id,
            new UpdateBookingStatusRequest { Status = BookingStatus.Accepted },
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Bookings.FindAsync(booking.Id);
        updated!.Status.Should().Be(BookingStatus.Accepted);
    }

    [Fact]
    public async Task UpdateBookingStatus_InvalidTransition_ReturnsBadRequest()
    {
        var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.UpdateBookingStatus(
            booking.Id,
            new UpdateBookingStatusRequest { Status = BookingStatus.Cancelled },
            CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    // ===== VERIFY DECISION =====

    [Fact]
    public async Task VerifyDecision_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.VerifyDecision(
            Guid.NewGuid(),
            new VerifyDecisionRequest { Approved = true },
            CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task VerifyDecision_Approve_SetsVerifiedAndSendsMessage()
    {
        var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.VerificationStatus = VerificationStatus.Pending;
        craftsman.IsVerified = false;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var adminId = Guid.NewGuid();
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        var result = await controller.VerifyDecision(
            craftsman.Id,
            new VerifyDecisionRequest { Approved = true },
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Users.FindAsync(craftsman.Id);
        updated!.IsVerified.Should().BeTrue();
        updated.VerificationStatus.Should().Be(VerificationStatus.Approved);
        updated.VerificationDeniedReason.Should().BeNull();
        _messageService.Verify(m => m.SendMessageAsync(
            adminId, craftsman.Id, It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VerifyDecision_Deny_SetsStatusAndReasonAndSendsMessage()
    {
        var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.VerificationStatus = VerificationStatus.Pending;
        craftsman.IsVerified = false;
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var adminId = Guid.NewGuid();
        ControllerTestHelper.SetUserClaims(controller, adminId, "Admin");

        var result = await controller.VerifyDecision(
            craftsman.Id,
            new VerifyDecisionRequest { Approved = false, Reason = "Unclear documents" },
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        var updated = await db.Users.FindAsync(craftsman.Id);
        updated!.IsVerified.Should().BeFalse();
        updated.VerificationStatus.Should().Be(VerificationStatus.Denied);
        updated.VerificationDeniedReason.Should().Be("Unclear documents");
        _messageService.Verify(m => m.SendMessageAsync(
            adminId, craftsman.Id, It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ===== PENDING VERIFICATIONS =====

    [Fact]
    public async Task GetPendingVerifications_ReturnsOnlyPendingUsers()
    {
        var db = TestDbContextFactory.Create();
        var pending = TestDataSeeder.CreateCraftsman(firstName: "Pending", lastName: "User");
        pending.VerificationStatus = VerificationStatus.Pending;
        var approved = TestDataSeeder.CreateCraftsman(firstName: "Approved", lastName: "User");
        approved.VerificationStatus = VerificationStatus.Approved;
        approved.IsVerified = true;
        var none = TestDataSeeder.CreateCustomer(firstName: "None", lastName: "User");
        none.VerificationStatus = VerificationStatus.None;
        db.Users.AddRange(pending, approved, none);
        await db.SaveChangesAsync();

        var controller = CreateController(db);
        var result = await controller.GetPendingVerifications(1, 20);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        response.Items.Should().ContainSingle();
        response.Items[0].FullName.Should().Be("Pending User");
    }

    // ===== MAKE ADMIN =====

    [Fact]
    public async Task MakeAdmin_NotFound_Returns404()
    {
        var db = TestDbContextFactory.Create();
        _userManager.Setup(m => m.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((ApplicationUser?)null);
        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.MakeAdmin(Guid.NewGuid(), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task MakeAdmin_HappyPath_AddsAdminRole()
    {
        var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCraftsman();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        _userManager.Setup(m => m.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _userManager.Setup(m => m.AddToRoleAsync(user, "Admin"))
            .ReturnsAsync(IdentityResult.Success);

        var controller = CreateController(db);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");

        var result = await controller.MakeAdmin(user.Id, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        _userManager.Verify(m => m.AddToRoleAsync(user, "Admin"), Times.Once);
    }
}
