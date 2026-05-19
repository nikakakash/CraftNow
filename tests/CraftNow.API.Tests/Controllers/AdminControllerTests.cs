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
            TestDoubles.NoOpCreditService());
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
}
