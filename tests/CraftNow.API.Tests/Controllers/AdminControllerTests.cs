using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class AdminControllerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;

    public AdminControllerTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private AdminController CreateController(ApplicationDbContext db)
    {
        var controller = new AdminController(db, _userManager.Object);
        ControllerTestHelper.SetUserClaims(controller, Guid.NewGuid(), "Admin");
        return controller;
    }

    // ===== STATS =====

    [Fact]
    public async Task GetStats_EmptyDatabase_ReturnsZeroCounts()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = okResult.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.TotalUsers.Should().Be(0);
        stats.TotalCraftsmen.Should().Be(0);
        stats.TotalCustomers.Should().Be(0);
        stats.TotalBookings.Should().Be(0);
        stats.TotalJobs.Should().Be(0);
        stats.TotalReviews.Should().Be(0);
        stats.TotalBids.Should().Be(0);
    }

    [Fact]
    public async Task GetStats_WithData_ReturnsCorrectCounts()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);

        var review = TestDataSeeder.CreateReview(customer.Id, craftsman.Id);
        db.Reviews.Add(review);

        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = okResult.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.TotalUsers.Should().Be(2);
        stats.TotalCraftsmen.Should().Be(1);
        stats.TotalCustomers.Should().Be(1);
        stats.TotalBookings.Should().Be(1);
        stats.TotalJobs.Should().Be(1);
        stats.TotalBids.Should().Be(1);
        stats.TotalReviews.Should().Be(1);
    }

    [Fact]
    public async Task GetStats_ReturnsBookingsByStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);

        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = okResult.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.BookingsByStatus.Should().ContainKey("Pending").WhoseValue.Should().Be(2);
        stats.BookingsByStatus.Should().ContainKey("Completed").WhoseValue.Should().Be(1);
    }

    [Fact]
    public async Task GetStats_ReturnsRecentUsers()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        for (int i = 0; i < 15; i++)
        {
            db.Users.Add(TestDataSeeder.CreateCustomer(firstName: $"User{i}"));
        }
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetStats();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var stats = okResult.Value.Should().BeOfType<AdminStatsDto>().Subject;
        stats.RecentUsers.Should().HaveCount(10);
    }

    // ===== USERS =====

    [Fact]
    public async Task GetUsers_ReturnsAllUsers()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        db.Users.Add(TestDataSeeder.CreateCustomer());
        db.Users.Add(TestDataSeeder.CreateCraftsman());
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUsers(null, null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        response.TotalCount.Should().Be(2);
        response.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetUsers_FilterByRole_ReturnsOnlyMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        db.Users.Add(TestDataSeeder.CreateCustomer());
        db.Users.Add(TestDataSeeder.CreateCraftsman());
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUsers("Craftsman", null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        response.TotalCount.Should().Be(1);
        response.Items.Should().AllSatisfy(u => u.Role.Should().Be("Craftsman"));
    }

    [Fact]
    public async Task GetUsers_SearchByName_ReturnsMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        db.Users.Add(TestDataSeeder.CreateCustomer(firstName: "Alice", lastName: "Johnson"));
        db.Users.Add(TestDataSeeder.CreateCustomer(firstName: "Bob", lastName: "Smith"));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUsers(null, "Alice");

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        response.TotalCount.Should().Be(1);
        response.Items.First().FullName.Should().Contain("Alice");
    }

    [Fact]
    public async Task GetUsers_Pagination_ReturnsCorrectPage()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        for (int i = 0; i < 25; i++)
        {
            db.Users.Add(TestDataSeeder.CreateCustomer(firstName: $"User{i:D2}"));
        }
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUsers(null, null, page: 2, pageSize: 10);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<AdminUserDto>>().Subject;
        response.TotalCount.Should().Be(25);
        response.Items.Should().HaveCount(10);
        response.Page.Should().Be(2);
    }

    [Fact]
    public async Task GetUser_ExistingId_ReturnsUser()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var user = TestDataSeeder.CreateCustomer(id: userId, firstName: "Alice", lastName: "Jones");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUser(userId);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var dto = okResult.Value.Should().BeOfType<AdminUserDto>().Subject;
        dto.Id.Should().Be(userId);
        dto.FullName.Should().Be("Alice Jones");
    }

    [Fact]
    public async Task GetUser_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetUser(Guid.NewGuid());

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateUser_BanUser_SetsIsBanned()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        db.Users.Add(TestDataSeeder.CreateCustomer(id: userId));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateUser(userId, new AdminUpdateUserRequest { IsBanned = true });

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var user = await db.Users.FindAsync(userId);
        user!.IsBanned.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateUser_VerifyUser_SetsIsVerified()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        db.Users.Add(TestDataSeeder.CreateCustomer(id: userId));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateUser(userId, new AdminUpdateUserRequest { IsVerified = true });

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var user = await db.Users.FindAsync(userId);
        user!.IsVerified.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateUser_ChangeRole_UpdatesRole()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        db.Users.Add(TestDataSeeder.CreateCustomer(id: userId));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateUser(userId, new AdminUpdateUserRequest { Role = (int)UserRole.Craftsman });

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var user = await db.Users.FindAsync(userId);
        user!.Role.Should().Be(UserRole.Craftsman);
    }

    [Fact]
    public async Task UpdateUser_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateUser(Guid.NewGuid(), new AdminUpdateUserRequest { IsBanned = true });

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteUser_ExistingUser_RemovesFromDatabase()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        db.Users.Add(TestDataSeeder.CreateCustomer(id: userId));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteUser(userId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        (await db.Users.AnyAsync(u => u.Id == userId)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteUser_RemovesRelatedData()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var craftsmanId = Guid.NewGuid();
        var customer = TestDataSeeder.CreateCustomer(id: userId);
        var craftsman = TestDataSeeder.CreateCraftsman(id: craftsmanId);
        db.Users.AddRange(customer, craftsman);

        var booking = TestDataSeeder.CreateBooking(userId, craftsmanId);
        db.Bookings.Add(booking);

        var job = TestDataSeeder.CreateJobRequest(userId);
        db.JobRequests.Add(job);

        var review = TestDataSeeder.CreateReview(userId, craftsmanId);
        db.Reviews.Add(review);

        var favorite = new Favorite { Id = Guid.NewGuid(), UserId = userId, CraftsmanId = craftsmanId };
        db.Favorites.Add(favorite);

        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteUser(userId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        (await db.Bookings.AnyAsync(b => b.CustomerId == userId)).Should().BeFalse();
        (await db.JobRequests.AnyAsync(j => j.CustomerId == userId)).Should().BeFalse();
        (await db.Reviews.AnyAsync(r => r.ReviewerId == userId)).Should().BeFalse();
        (await db.Favorites.AnyAsync(f => f.UserId == userId)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteUser_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteUser(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task MakeAdmin_ExistingUser_CallsAddToRoleAsync()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var user = TestDataSeeder.CreateCustomer(id: userId);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        _userManager.Setup(m => m.FindByIdAsync(userId.ToString())).ReturnsAsync(user);
        _userManager.Setup(m => m.AddToRoleAsync(user, "Admin")).ReturnsAsync(IdentityResult.Success);

        var controller = CreateController(db);

        // Act
        var result = await controller.MakeAdmin(userId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        _userManager.Verify(m => m.AddToRoleAsync(user, "Admin"), Times.Once);
    }

    // ===== BOOKINGS =====

    [Fact]
    public async Task GetBookings_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetBookings(null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<object>>().Subject;
        response.TotalCount.Should().Be(2);
        response.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetBookings_FilterByStatus_ReturnsMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending));
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Completed));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetBookings(status: (int)BookingStatus.Pending);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<object>>().Subject;
        response.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task UpdateBookingStatus_ExistingBooking_UpdatesStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var bookingId = Guid.NewGuid();
        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, id: bookingId, status: BookingStatus.Pending));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateBookingStatus(bookingId, new UpdateBookingStatusRequest { Status = BookingStatus.Completed });

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var booking = await db.Bookings.FindAsync(bookingId);
        booking!.Status.Should().Be(BookingStatus.Completed);
    }

    [Fact]
    public async Task UpdateBookingStatus_NonExistentBooking_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.UpdateBookingStatus(Guid.NewGuid(), new UpdateBookingStatusRequest { Status = BookingStatus.Completed });

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    // ===== JOBS =====

    [Fact]
    public async Task GetJobs_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id));
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetJobs(null, null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<object>>().Subject;
        response.TotalCount.Should().Be(2);
        response.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetJobs_FilterByStatus_ReturnsMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open));
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Completed));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetJobs(status: (int)JobRequestStatus.Open, trade: null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<object>>().Subject;
        response.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task DeleteJob_ExistingJob_RemovesFromDatabase()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var jobId = Guid.NewGuid();
        var job = TestDataSeeder.CreateJobRequest(customer.Id, id: jobId);
        db.JobRequests.Add(job);

        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.Bids.Add(TestDataSeeder.CreateBid(jobId, craftsman.Id));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteJob(jobId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        (await db.JobRequests.AnyAsync(j => j.Id == jobId)).Should().BeFalse();
        (await db.Bids.AnyAsync(b => b.JobRequestId == jobId)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteJob_NonExistentJob_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteJob(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    // ===== REVIEWS =====

    [Fact]
    public async Task GetReviews_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5));
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.GetReviews();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<PaginatedResponse<object>>().Subject;
        response.TotalCount.Should().Be(2);
        response.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeleteReview_ExistingReview_RemovesFromDatabase()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var reviewId = Guid.NewGuid();
        db.Reviews.Add(TestDataSeeder.CreateReview(customer.Id, craftsman.Id, id: reviewId));
        await db.SaveChangesAsync();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteReview(reviewId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        (await db.Reviews.AnyAsync(r => r.Id == reviewId)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteReview_NonExistentReview_ReturnsNotFound()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var controller = CreateController(db);

        // Act
        var result = await controller.DeleteReview(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }
}
