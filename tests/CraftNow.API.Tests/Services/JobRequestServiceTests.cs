using FluentAssertions;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class JobRequestServiceTests
{
    [Fact]
    public async Task CreateJobRequestAsync_ValidRequest_ReturnsJobRequestDto()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Need a plumber urgently",
            Budget = 200m
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.Should().NotBeNull();
        result.Description.Should().Be("Need a plumber urgently");
    }

    [Fact]
    public async Task CreateJobRequestAsync_SetsOpenStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix pipes",
            Budget = 100m
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.Status.Should().Be(JobRequestStatus.Open);
    }

    [Fact]
    public async Task CreateJobRequestAsync_AssignsNewGuidId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix pipes"
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateJobRequestAsync_SetsCustomerId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix pipes"
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.CustomerId.Should().Be(customer.Id);
    }

    [Fact]
    public async Task CreateJobRequestAsync_MapsAllFields()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer(firstName: "Nino", lastName: "Gelashvili");
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Electrician,
            Description = "Rewire kitchen",
            Budget = 500m
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.TradeType.Should().Be(TradeType.Electrician);
        result.Description.Should().Be("Rewire kitchen");
        result.Budget.Should().Be(500m);
        result.CustomerName.Should().Be("Nino Gelashvili");
    }

    [Fact]
    public async Task CreateJobRequestAsync_NullBudget_IsAllowed()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix pipes",
            Budget = null
        };

        // Act
        var result = await sut.CreateJobRequestAsync(customer.Id, request);

        // Assert
        result.Budget.Should().BeNull();
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_OnlyReturnsOpenStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        db.JobRequests.AddRange(
            TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open),
            TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress),
            TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Completed));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync();

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Status.Should().Be(JobRequestStatus.Open);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_FilterByTrade_ReturnsMatching()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        db.JobRequests.AddRange(
            TestDataSeeder.CreateJobRequest(customer.Id, trade: TradeType.Plumber),
            TestDataSeeder.CreateJobRequest(customer.Id, trade: TradeType.Electrician));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync(TradeType.Plumber);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].TradeType.Should().Be(TradeType.Plumber);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_NoTradeFilter_ReturnsAllOpen()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        db.JobRequests.AddRange(
            TestDataSeeder.CreateJobRequest(customer.Id, trade: TradeType.Plumber),
            TestDataSeeder.CreateJobRequest(customer.Id, trade: TradeType.Electrician));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync(null);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_NoOpenRequests_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        db.JobRequests.Add(
            TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Completed));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync();

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_OrderedByCreatedAtDescending()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        var older = TestDataSeeder.CreateJobRequest(customer.Id);
        older.CreatedAt = DateTime.UtcNow.AddDays(-5);
        var newer = TestDataSeeder.CreateJobRequest(customer.Id);
        newer.CreatedAt = DateTime.UtcNow;
        db.JobRequests.AddRange(older, newer);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync();

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items[0].CreatedAt.Should().BeAfter(result.Items[1].CreatedAt);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_PageSizeExceedsCap_ClampsToMax()
    {
        // D2: the endpoint is public and previously honored arbitrary pageSize
        // values — a `?pageSize=9999999` request would materialize tens of
        // millions of rows via the Customer/Bids/Craftsman includes. Service
        // now clamps to [1, 100]; verify the response reports the clamped value.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        // Seed enough rows that we'd notice the clamp: 3 is enough for the
        // PageSize echo, we don't need to actually fill 100+.
        for (var i = 0; i < 3; i++)
        {
            db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id));
        }
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync(pageSize: 9_999_999);

        // Assert
        result.PageSize.Should().Be(100);
        result.Items.Count.Should().BeLessOrEqualTo(100);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_PageSizeBelowOne_ClampsToOne()
    {
        // D2: symmetric clamp on the low end so negative / zero inputs don't
        // break the Skip/Take arithmetic or return zero pages of data.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        db.JobRequests.Add(TestDataSeeder.CreateJobRequest(customer.Id));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetOpenJobRequestsAsync(pageSize: 0);

        // Assert
        result.PageSize.Should().Be(1);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_IncludesBids()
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

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act — pass customer as viewer so they see full details of their own job
        var result = await sut.GetOpenJobRequestsAsync(viewerId: customer.Id);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items[0].Bids.Should().ContainSingle();
        result.Items[0].BidCount.Should().Be(1);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_ExistingRequest_ReturnsDto()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetJobRequestByIdAsync(job.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(job.Id);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_NonExistentId_ReturnsNull()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetJobRequestByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_IncludesCustomerName()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer(firstName: "Nino", lastName: "Gelashvili");
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetJobRequestByIdAsync(job.Id);

        // Assert
        result.Should().NotBeNull();
        result!.CustomerName.Should().Be("Nino Gelashvili");
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_IncludesBidsWithCraftsmanInfo()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman(firstName: "Gio", lastName: "Beridze");
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetJobRequestByIdAsync(job.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Bids.Should().ContainSingle();
        result.Bids[0].CraftsmanName.Should().Be("Gio Beridze");
        result.Bids[0].CraftsmanId.Should().Be(craftsman.Id);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_BidsIncludeCraftsmanRating()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 5),
            TestDataSeeder.CreateReview(customer.Id, craftsman.Id, rating: 3));
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.GetJobRequestByIdAsync(job.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Bids[0].CraftsmanRating.Should().Be(4.0);
    }

    // --- CreateBidAsync Tests ---

    [Fact]
    public async Task CreateBidAsync_ValidRequest_AddsBidToJobRequest()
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 200m, Message = "I can help" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        result.Bids.Should().ContainSingle();
        result.BidCount.Should().Be(1);
    }

    [Fact]
    public async Task CreateBidAsync_JobRequestNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());
        var request = new CreateBidRequest { Price = 200m, Message = "I can help" };

        // Act
        var act = () => sut.CreateBidAsync(Guid.NewGuid(), Guid.NewGuid(), request);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Job request not found*");
    }

    [Fact]
    public async Task CreateBidAsync_JobRequestNotOpen_ThrowsInvalidOperationException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 200m, Message = "I can help" };

        // Act
        var act = () => sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*no longer open*");
    }

    [Fact]
    public async Task CreateBidAsync_DuplicateBid_ThrowsInvalidOperationException()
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

        var existingBid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(existingBid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 300m, Message = "Another bid" };

        // Act
        var act = () => sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already placed a bid*");
    }

    [Fact]
    public async Task CreateBidAsync_DifferentCraftsman_AllowsMultipleBids()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var craftsman2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, craftsman1, craftsman2);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var existingBid = TestDataSeeder.CreateBid(job.Id, craftsman1.Id);
        db.Bids.Add(existingBid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 250m, Message = "My bid" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman2.Id, request);

        // Assert
        result.Bids.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateBidAsync_MapsPrice()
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 350m, Message = "Fair price" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        result.Bids.Should().ContainSingle()
            .Which.Price.Should().Be(350m);
    }

    [Fact]
    public async Task CreateBidAsync_MapsMessage()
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var request = new CreateBidRequest { Price = 100m, Message = "I am experienced" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        result.Bids.Should().ContainSingle()
            .Which.Message.Should().Be("I am experienced");
    }

    // --- AcceptBidAsync Tests ---

    [Fact]
    public async Task AcceptBidAsync_ValidRequest_AcceptsBidAndRejectsOthers()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var craftsman2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, craftsman1, craftsman2);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var bid1 = TestDataSeeder.CreateBid(job.Id, craftsman1.Id);
        var bid2 = TestDataSeeder.CreateBid(job.Id, craftsman2.Id);
        db.Bids.AddRange(bid1, bid2);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.AcceptBidAsync(job.Id, bid1.Id, customer.Id);

        // Assert
        var acceptedBid = result.Bids.First(b => b.Id == bid1.Id);
        var rejectedBid = result.Bids.First(b => b.Id == bid2.Id);
        acceptedBid.Status.Should().Be(BidStatus.Accepted);
        rejectedBid.Status.Should().Be(BidStatus.Rejected);
    }

    [Fact]
    public async Task AcceptBidAsync_SetsJobRequestStatusToInProgress()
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

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        // Assert
        result.Status.Should().Be(JobRequestStatus.InProgress);
    }

    [Fact]
    public async Task AcceptBidAsync_SetsUpdatedAt()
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

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());
        var beforeAccept = DateTime.UtcNow;

        // Act
        await sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        // Assert
        var updatedJob = await db.JobRequests.FindAsync(job.Id);
        updatedJob!.UpdatedAt.Should().NotBeNull();
        updatedJob.UpdatedAt!.Value.Should().BeOnOrAfter(beforeAccept);
    }

    [Fact]
    public async Task AcceptBidAsync_JobRequestNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var act = () => sut.AcceptBidAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Job request not found*");
    }

    [Fact]
    public async Task AcceptBidAsync_WrongCustomer_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var otherCustomer = TestDataSeeder.CreateCustomer(id: Guid.NewGuid());
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, otherCustomer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var act = () => sut.AcceptBidAsync(job.Id, bid.Id, otherCustomer.Id);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Only the job poster*");
    }

    [Fact]
    public async Task AcceptBidAsync_BidNotFound_ThrowsKeyNotFoundException()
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

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var act = () => sut.AcceptBidAsync(job.Id, Guid.NewGuid(), customer.Id);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Bid not found*");
    }

    [Fact]
    public async Task AcceptBidAsync_SingleBid_AcceptsWithNoRejections()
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

        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        // Assert
        result.Bids.Should().ContainSingle();
        result.Bids[0].Status.Should().Be(BidStatus.Accepted);
    }

    [Fact]
    public async Task AcceptBidAsync_MultipleBids_RejectsAllExceptAccepted()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        var c3 = TestDataSeeder.CreateCraftsman(phone: "+995591000003");
        db.Users.AddRange(customer, c1, c2, c3);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();

        var bid1 = TestDataSeeder.CreateBid(job.Id, c1.Id);
        var bid2 = TestDataSeeder.CreateBid(job.Id, c2.Id);
        var bid3 = TestDataSeeder.CreateBid(job.Id, c3.Id);
        db.Bids.AddRange(bid1, bid2, bid3);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        // Act
        var result = await sut.AcceptBidAsync(job.Id, bid2.Id, customer.Id);

        // Assert
        result.Bids.Should().HaveCount(3);
        result.Bids.Where(b => b.Status == BidStatus.Accepted).Should().ContainSingle()
            .Which.Id.Should().Be(bid2.Id);
        result.Bids.Where(b => b.Status == BidStatus.Rejected).Should().HaveCount(2);
    }

    // --- H4: state guards around AcceptBidAsync ---
    // These guards protect the customer from a double-click / two-tabs race:
    // if a second accept call races the first, the later call must refuse
    // rather than silently marking a second bid Accepted and triggering a
    // duplicate "your bid was accepted" notification.

    [Fact]
    public async Task AcceptBidAsync_JobAlreadyInProgress_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.InProgress);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var act = () => sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*status*");
    }

    [Fact]
    public async Task AcceptBidAsync_JobCompleted_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Completed);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var act = () => sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task AcceptBidAsync_BidAlreadyAccepted_Throws()
    {
        // Defends against double-click: even if the job somehow stayed Open,
        // a bid that's already Accepted can't be re-accepted.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Accepted);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var act = () => sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task AcceptBidAsync_BidAlreadyRejected_Throws()
    {
        // A rejected bid is terminal. If the customer changes their mind,
        // they need the craftsman to place a new bid, not revive the old one.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var job = TestDataSeeder.CreateJobRequest(customer.Id, status: JobRequestStatus.Open);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Rejected);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService());

        var act = () => sut.AcceptBidAsync(job.Id, bid.Id, customer.Id);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
