using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Entities;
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());
        var request = new CreateBidRequest { Price = 200m, Message = "I can help" };

        // Act
        var act = () => sut.CreateBidAsync(Guid.NewGuid(), craftsman.Id, request);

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var request = new CreateBidRequest { Price = 300m, Message = "Another bid" };

        // Act
        var act = () => sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already applied*");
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var request = new CreateBidRequest { Price = 250m, Message = "My bid" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman2.Id, request);

        // Assert — a craftsman viewer only sees their own bid in the list, but
        // BidCount reflects the true total (offer model hides competitors).
        result.BidCount.Should().Be(2);
        var total = await db.Bids.CountAsync(b => b.JobRequestId == job.Id);
        total.Should().Be(2);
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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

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
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var request = new CreateBidRequest { Price = 100m, Message = "I am experienced" };

        // Act
        var result = await sut.CreateBidAsync(job.Id, craftsman.Id, request);

        // Assert
        result.Bids.Should().ContainSingle()
            .Which.Message.Should().Be("I am experienced");
    }

    // --- Applicant cap (max 5) ---

    [Fact]
    public async Task CreateBidAsync_SixthApplicant_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var craftsmen = Enumerable.Range(1, 6)
            .Select(i => TestDataSeeder.CreateCraftsman(phone: $"+99559100000{i}"))
            .ToList();
        db.Users.AddRange(craftsmen);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        for (int i = 0; i < 5; i++)
            db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsmen[i].Id));
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var act = () => sut.CreateBidAsync(job.Id, craftsmen[5].Id, new CreateBidRequest { Price = 100m, Message = "me too" });

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*limit of 5 applicants*");
    }

    // --- Offer flow: SendOfferAsync ---

    [Fact]
    public async Task SendOfferAsync_SetsBidToOffered()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid.Id, customer.Id);

        (await db.Bids.FindAsync(bid.Id))!.Status.Should().Be(BidStatus.Offered);
    }

    [Fact]
    public async Task SendOfferAsync_WrongCustomer_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var otherCustomer = TestDataSeeder.CreateCustomer(id: Guid.NewGuid());
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, otherCustomer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var act = () => sut.SendOfferAsync(job.Id, bid.Id, otherCustomer.Id);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task SendOfferAsync_SecondOutstandingOffer_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, c1, c2);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid1 = TestDataSeeder.CreateBid(job.Id, c1.Id);
        var bid2 = TestDataSeeder.CreateBid(job.Id, c2.Id);
        db.Bids.AddRange(bid1, bid2);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid1.Id, customer.Id);
        var act = () => sut.SendOfferAsync(job.Id, bid2.Id, customer.Id);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*outstanding offer*");
    }

    // --- Offer flow: RespondToOfferAsync ---

    [Fact]
    public async Task RespondToOfferAsync_Accept_ChargesCoinsSealsDealAndRejectsOthers()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, c1, c2);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid1 = TestDataSeeder.CreateBid(job.Id, c1.Id);
        var bid2 = TestDataSeeder.CreateBid(job.Id, c2.Id);
        db.Bids.AddRange(bid1, bid2);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = c1.Id, Balance = 10 });
        await db.SaveChangesAsync();
        // Real credit service so the budget-scaled charge + JobUnlock actually happen.
        // The seeded job has Budget = 100 → the 100–300 tier → 3 coins.
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid1.Id, customer.Id);
        var result = await sut.RespondToOfferAsync(job.Id, bid1.Id, c1.Id, accept: true);

        result.Status.Should().Be(JobRequestStatus.InProgress);
        (await db.Bids.FindAsync(bid1.Id))!.Status.Should().Be(BidStatus.Accepted);
        (await db.Bids.FindAsync(bid2.Id))!.Status.Should().Be(BidStatus.Rejected);
        (await db.CreditBalances.FirstAsync(b => b.CraftsmanId == c1.Id)).Balance.Should().Be(7); // 10 − 3
        (await db.JobUnlocks.AnyAsync(u => u.CraftsmanId == c1.Id && u.JobRequestId == job.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task RespondToOfferAsync_Decline_NoChargeAndAllowsReoffer()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, c1, c2);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid1 = TestDataSeeder.CreateBid(job.Id, c1.Id);
        var bid2 = TestDataSeeder.CreateBid(job.Id, c2.Id);
        db.Bids.AddRange(bid1, bid2);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = c1.Id, Balance = 10 });
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid1.Id, customer.Id);
        await sut.RespondToOfferAsync(job.Id, bid1.Id, c1.Id, accept: false);

        (await db.Bids.FindAsync(bid1.Id))!.Status.Should().Be(BidStatus.Declined);
        (await db.CreditBalances.FirstAsync(b => b.CraftsmanId == c1.Id)).Balance.Should().Be(10);
        // Job still Open → the client can now offer the other applicant.
        var reoffer = () => sut.SendOfferAsync(job.Id, bid2.Id, customer.Id);
        await reoffer.Should().NotThrowAsync();
    }

    [Fact]
    public async Task RespondToOfferAsync_InsufficientCoins_ThrowsAndLeavesOfferOpen()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id);
        db.Bids.Add(bid);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 2 }); // < 3 (Budget 100 tier)
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid.Id, customer.Id);
        var act = () => sut.RespondToOfferAsync(job.Id, bid.Id, craftsman.Id, accept: true);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient coins*");
        (await db.Bids.FindAsync(bid.Id))!.Status.Should().Be(BidStatus.Offered); // unchanged
        (await db.JobUnlocks.AnyAsync(u => u.CraftsmanId == craftsman.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task RespondToOfferAsync_NotYourOffer_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var c1 = TestDataSeeder.CreateCraftsman(phone: "+995591000001");
        var c2 = TestDataSeeder.CreateCraftsman(phone: "+995591000002");
        db.Users.AddRange(customer, c1, c2);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid1 = TestDataSeeder.CreateBid(job.Id, c1.Id);
        db.Bids.Add(bid1);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        await sut.SendOfferAsync(job.Id, bid1.Id, customer.Id);
        var act = () => sut.RespondToOfferAsync(job.Id, bid1.Id, c2.Id, accept: true);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task RespondToOfferAsync_NoActiveOffer_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id); // still Pending, never offered
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var act = () => sut.RespondToOfferAsync(job.Id, bid.Id, craftsman.Id, accept: true);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*no active offer*");
    }

    // --- Redaction (anti-bypass) ---

    [Fact]
    public async Task GetOpenJobRequestsAsync_AnonymousViewer_ShowsBudgetAndPhotosButHidesContact()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        job.Budget = 250m;
        job.ContactPhone = "+995599112233";
        job.ImageUrls = new List<string> { "https://example.com/a.jpg" };
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        // FreeStage off + anonymous viewer (no viewerId) → redaction active.
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(allUnlocked: false), TestDoubles.TestConfig());

        var result = await sut.GetOpenJobRequestsAsync();

        var dto = result.Items.Should().ContainSingle().Subject;
        dto.Budget.Should().Be(250m);            // enticing info shown
        dto.ImageUrls.Should().ContainSingle();  // photos shown
        dto.ContactPhone.Should().BeNull();      // contact hidden
        dto.CustomerName.Should().BeEmpty();     // identity hidden
    }

    // --- Verification gate (unverified craftsmen blocked) ---

    [Fact]
    public async Task CreateBidAsync_UnverifiedCraftsman_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = false;
        craftsman.VerificationStatus = VerificationStatus.Pending;
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var act = () => sut.CreateBidAsync(job.Id, craftsman.Id, new CreateBidRequest { Price = 100m, Message = "hi" });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*verified*");
    }

    [Fact]
    public async Task RespondToOfferAsync_UnverifiedCraftsman_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = false;
        craftsman.VerificationStatus = VerificationStatus.Pending;
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        db.JobRequests.Add(job);
        var bid = TestDataSeeder.CreateBid(job.Id, craftsman.Id, status: BidStatus.Offered);
        db.Bids.Add(bid);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var act = () => sut.RespondToOfferAsync(job.Id, bid.Id, craftsman.Id, accept: true);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*verified*");
    }

    // ── AcceptCost on the DTO ────────────────────────────────────────────
    // The client labels the accept button and checks affordability from this field. It used
    // to read a single flat config value instead, which both showed the wrong price and
    // refused accepts a craftsman could afford. It must always equal what will be charged.

    [Theory]
    [InlineData(80.0, 2)]
    [InlineData(150.0, 3)]
    [InlineData(500.0, 4)]
    [InlineData(1000.0, 6)]
    public async Task GetJobRequestByIdAsync_CraftsmanViewer_AcceptCostMatchesBudgetTier(
        double budget, int expectedCost)
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        job.Budget = (decimal)budget;
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        // Real credit service so the tier table — not a mock's fixed answer — drives the cost.
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        var result = await sut.GetJobRequestByIdAsync(job.Id, viewerId: craftsman.Id);

        result!.AcceptCost.Should().Be(expectedCost);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_Owner_AcceptCostIsZero()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        job.Budget = 1000m;
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        var result = await sut.GetJobRequestByIdAsync(job.Id, viewerId: customer.Id);

        result!.AcceptCost.Should().Be(0);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_AlreadyCharged_AcceptCostIsZero()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        job.Budget = 1000m;
        db.JobRequests.Add(job);
        db.JobUnlocks.Add(new JobUnlock { CraftsmanId = craftsman.Id, JobRequestId = job.Id, CreditsSpent = 6 });
        await db.SaveChangesAsync();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db), TestDoubles.TestConfig());

        var result = await sut.GetJobRequestByIdAsync(job.Id, viewerId: craftsman.Id);

        result!.AcceptCost.Should().Be(0);
    }

    [Fact]
    public async Task GetJobRequestByIdAsync_FreeStage_AcceptCostIsZero()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        var job = TestDataSeeder.CreateJobRequest(customer.Id);
        job.Budget = 1000m;
        db.JobRequests.Add(job);
        await db.SaveChangesAsync();
        var freeStageConfig = TestDoubles.TestConfig(freeStage: true);
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.RealCreditService(db, freeStageConfig), freeStageConfig);

        var result = await sut.GetJobRequestByIdAsync(job.Id, viewerId: craftsman.Id);

        result!.AcceptCost.Should().Be(0);
    }
}
