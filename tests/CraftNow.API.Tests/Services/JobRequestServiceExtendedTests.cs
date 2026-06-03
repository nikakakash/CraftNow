using FluentAssertions;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class JobRequestServiceExtendedTests
{
    // --- CompleteJobRequestAsync Tests ---

    // 1
    [Fact]
    public async Task CompleteJobRequestAsync_ValidRequest_SetsCompletedStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var result = await sut.CompleteJobRequestAsync(job.Id, customer.Id);

        // Assert
        result.Status.Should().Be(JobRequestStatus.Completed);
    }

    // 2
    [Fact]
    public async Task CompleteJobRequestAsync_SetsUpdatedAt()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var beforeComplete = DateTime.UtcNow;
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        await sut.CompleteJobRequestAsync(job.Id, customer.Id);

        // Assert
        var updatedJob = db.JobRequests.First(j => j.Id == job.Id);
        updatedJob.UpdatedAt.Should().NotBeNull();
        updatedJob.UpdatedAt!.Value.Should().BeOnOrAfter(beforeComplete);
    }

    // 3
    [Fact]
    public async Task CompleteJobRequestAsync_JobNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.CompleteJobRequestAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Job request not found*");
    }

    // 4
    [Fact]
    public async Task CompleteJobRequestAsync_WrongCustomer_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var otherUser = TestDataSeeder.CreateCustomer(firstName: "Other", lastName: "User");
        db.Users.AddRange(customer, otherUser);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.CompleteJobRequestAsync(job.Id, otherUser.Id);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Only the job poster*");
    }

    // 5
    [Fact]
    public async Task CompleteJobRequestAsync_NotInProgress_ThrowsInvalidOperationException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.CompleteJobRequestAsync(job.Id, customer.Id);

        // Assert — message wording tightened in M10 (goes through StateMachines).
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot complete*");
    }

    // --- DeleteJobRequestAsync Tests ---

    // 6
    [Fact]
    public async Task DeleteJobRequestAsync_ValidRequest_DeletesJob()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        await sut.DeleteJobRequestAsync(job.Id, customer.Id);

        // Assert
        db.JobRequests.Should().BeEmpty();
    }

    // 7
    [Fact]
    public async Task DeleteJobRequestAsync_DeletesRelatedBids()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        await sut.DeleteJobRequestAsync(job.Id, customer.Id);

        // Assert
        db.JobRequests.Should().BeEmpty();
        db.Bids.Should().BeEmpty();
    }

    // 8
    [Fact]
    public async Task DeleteJobRequestAsync_JobNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.DeleteJobRequestAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Job request not found*");
    }

    // 9
    [Fact]
    public async Task DeleteJobRequestAsync_WrongCustomer_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var otherUser = TestDataSeeder.CreateCustomer(firstName: "Other", lastName: "User");
        db.Users.AddRange(customer, otherUser);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.DeleteJobRequestAsync(job.Id, otherUser.Id);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Only the job poster*");
    }

    // 10
    [Fact]
    public async Task DeleteJobRequestAsync_NotOpen_ThrowsInvalidOperationException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var act = () => sut.DeleteJobRequestAsync(job.Id, customer.Id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Only open job requests*");
    }

    // --- GetJobRequestsForUserAsync Tests ---

    // 11
    [Fact]
    public async Task GetJobRequestsForUserAsync_AsCustomer_ReturnsOwnJobs()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var otherCustomer = TestDataSeeder.CreateCustomer(firstName: "Other", lastName: "Customer");
        db.Users.AddRange(customer, otherCustomer);
        var myJob = TestDataSeeder.CreateJobRequest(customer.Id);
        var otherJob = TestDataSeeder.CreateJobRequest(otherCustomer.Id);
        db.JobRequests.AddRange(myJob, otherJob);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var result = await sut.GetJobRequestsForUserAsync(customer.Id);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].CustomerId.Should().Be(customer.Id);
    }

    // 12
    [Fact]
    public async Task GetJobRequestsForUserAsync_AsCraftsman_ReturnsJobsWithBids()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var jobWithBid = TestDataSeeder.CreateJobRequest(customer.Id);
        var jobWithoutBid = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.AddRange(jobWithBid, jobWithoutBid);
        var bid = TestDataSeeder.CreateBid(jobWithBid.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var result = await sut.GetJobRequestsForUserAsync(craftsman.Id);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Id.Should().Be(jobWithBid.Id);
    }

    // 13
    [Fact]
    public async Task GetJobRequestsForUserAsync_NoJobs_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Act
        var result = await sut.GetJobRequestsForUserAsync(customer.Id);

        // Assert
        result.Items.Should().BeEmpty();
    }
}
