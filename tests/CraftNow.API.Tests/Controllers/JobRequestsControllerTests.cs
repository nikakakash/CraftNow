using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class JobRequestsControllerTests
{
    private readonly Mock<IJobRequestService> _jobRequestServiceMock;
    private readonly JobRequestsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public JobRequestsControllerTests()
    {
        _jobRequestServiceMock = new Mock<IJobRequestService>();
        // DbContext only exposed for the viewer-coord lookup in GetOpenJobRequests;
        // tests here stub the service layer directly so no rows are needed.
        var db = TestDbContextFactory.Create();
        _controller = new JobRequestsController(_jobRequestServiceMock.Object, db);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task GetOpenJobRequests_ReturnsOkWithList()
    {
        // Arrange
        var jobs = new PaginatedResponse<JobRequestDto>
        {
            Items = new List<JobRequestDto>
            {
                new() { Id = Guid.NewGuid(), Description = "Job A" },
                new() { Id = Guid.NewGuid(), Description = "Job B" }
            },
            TotalCount = 2,
            Page = 1,
            PageSize = 20
        };
        _jobRequestServiceMock
            .Setup(s => s.GetOpenJobRequestsAsync(null, null, 1, 20, It.IsAny<double?>(), It.IsAny<double?>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(jobs);

        // Act
        var result = await _controller.GetOpenJobRequests(null, null, 1, 20);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<PaginatedResponse<JobRequestDto>>().Subject;
        returned.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetOpenJobRequests_WithTradeFilter_PassesToService()
    {
        // Arrange
        var trade = TradeType.Electrician;
        _jobRequestServiceMock
            .Setup(s => s.GetOpenJobRequestsAsync(trade, null, 1, 20, It.IsAny<double?>(), It.IsAny<double?>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResponse<JobRequestDto> { Items = [], TotalCount = 0, Page = 1, PageSize = 20 });

        // Act
        await _controller.GetOpenJobRequests(trade, null, 1, 20);

        // Assert
        _jobRequestServiceMock.Verify(
            s => s.GetOpenJobRequestsAsync(trade, null, 1, 20, It.IsAny<double?>(), It.IsAny<double?>(), It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetJobRequest_Found_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var job = new JobRequestDto { Id = jobId, Description = "Test job" };
        _jobRequestServiceMock.Setup(s => s.GetJobRequestByIdAsync(jobId, It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(job);

        // Act
        var result = await _controller.GetJobRequest(jobId);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(job);
    }

    [Fact]
    public async Task GetJobRequest_NotFound_ReturnsNotFound()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.GetJobRequestByIdAsync(jobId, It.IsAny<Guid?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((JobRequestDto?)null);

        // Act
        var result = await _controller.GetJobRequest(jobId);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task CreateJobRequest_Success_ReturnsCreatedAtAction()
    {
        // Arrange
        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Need plumber for bathroom",
            Budget = 200m
        };
        var jobDto = new JobRequestDto
        {
            Id = Guid.NewGuid(),
            CustomerId = _userId,
            TradeType = request.TradeType,
            Description = request.Description,
            Budget = request.Budget
        };
        _jobRequestServiceMock.Setup(s => s.CreateJobRequestAsync(_userId, request, It.IsAny<CancellationToken>())).ReturnsAsync(jobDto);

        // Act
        var result = await _controller.CreateJobRequest(request);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(JobRequestsController.GetJobRequest));
        createdResult.Value.Should().BeEquivalentTo(jobDto);
    }

    [Fact]
    public async Task CreateJobRequest_UsesUserIdFromClaims()
    {
        // Arrange
        var request = new CreateJobRequestDto
        {
            TradeType = TradeType.Electrician,
            Description = "Install wiring"
        };
        _jobRequestServiceMock.Setup(s => s.CreateJobRequestAsync(It.IsAny<Guid>(), It.IsAny<CreateJobRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JobRequestDto { Id = Guid.NewGuid() });

        // Act
        await _controller.CreateJobRequest(request);

        // Assert
        _jobRequestServiceMock.Verify(s => s.CreateJobRequestAsync(_userId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateBid_Success_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var request = new CreateBidRequest { Price = 150m, Message = "I can do this" };
        var jobDto = new JobRequestDto { Id = jobId, BidCount = 1 };
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request, It.IsAny<CancellationToken>())).ReturnsAsync(jobDto);

        // Act
        var result = await _controller.CreateBid(jobId, request);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(jobDto);
    }

    [Fact]
    public async Task CreateBid_KeyNotFoundException_ReturnsBadRequest()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var request = new CreateBidRequest { Price = 100m, Message = "My bid" };
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Job request not found"));

        // Act
        var result = await _controller.CreateBid(jobId, request);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateBid_InvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var request = new CreateBidRequest { Price = 100m, Message = "My bid" };
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Already bid on this job"));

        // Act
        var result = await _controller.CreateBid(jobId, request);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateBid_UsesUserIdFromClaims()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var request = new CreateBidRequest { Price = 200m, Message = "Available now" };
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CreateBidRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JobRequestDto { Id = jobId });

        // Act
        await _controller.CreateBid(jobId, request);

        // Assert
        _jobRequestServiceMock.Verify(s => s.CreateBidAsync(jobId, _userId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendOffer_Success_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        var jobDto = new JobRequestDto { Id = jobId, Status = JobRequestStatus.Open };
        _jobRequestServiceMock.Setup(s => s.SendOfferAsync(jobId, bidId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(jobDto);

        // Act
        var result = await _controller.SendOffer(jobId, bidId);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(jobDto);
    }

    [Fact]
    public async Task SendOffer_UnauthorizedAccessException_ReturnsForbid()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.SendOfferAsync(jobId, bidId, _userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.SendOffer(jobId, bidId);

        // Assert
        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task SendOffer_KeyNotFoundException_ReturnsNotFound()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.SendOfferAsync(jobId, bidId, _userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Applicant not found"));

        // Act
        var result = await _controller.SendOffer(jobId, bidId);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RespondToOffer_Accept_ReturnsOkAndPassesAcceptFlag()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        var jobDto = new JobRequestDto { Id = jobId, Status = JobRequestStatus.InProgress };
        _jobRequestServiceMock.Setup(s => s.RespondToOfferAsync(jobId, bidId, _userId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(jobDto);

        // Act
        var result = await _controller.RespondToOffer(jobId, bidId, new OfferResponseRequest { Accept = true });

        // Assert
        result.Result.Should().BeOfType<OkObjectResult>();
        _jobRequestServiceMock.Verify(s => s.RespondToOfferAsync(jobId, bidId, _userId, true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RespondToOffer_Decline_PassesFalseFlag()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.RespondToOfferAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JobRequestDto { Id = jobId });

        // Act
        await _controller.RespondToOffer(jobId, bidId, new OfferResponseRequest { Accept = false });

        // Assert
        _jobRequestServiceMock.Verify(s => s.RespondToOfferAsync(jobId, bidId, _userId, false, It.IsAny<CancellationToken>()), Times.Once);
    }
}
