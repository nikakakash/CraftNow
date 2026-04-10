using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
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
        _controller = new JobRequestsController(_jobRequestServiceMock.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task GetOpenJobRequests_ReturnsOkWithList()
    {
        // Arrange
        var jobs = new List<JobRequestDto>
        {
            new() { Id = Guid.NewGuid(), Description = "Job A" },
            new() { Id = Guid.NewGuid(), Description = "Job B" }
        };
        _jobRequestServiceMock.Setup(s => s.GetOpenJobRequestsAsync(null)).ReturnsAsync(jobs);

        // Act
        var result = await _controller.GetOpenJobRequests(null);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedList = okResult.Value.Should().BeAssignableTo<List<JobRequestDto>>().Subject;
        returnedList.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetOpenJobRequests_WithTradeFilter_PassesToService()
    {
        // Arrange
        var trade = TradeType.Electrician;
        _jobRequestServiceMock.Setup(s => s.GetOpenJobRequestsAsync(trade))
            .ReturnsAsync(new List<JobRequestDto>());

        // Act
        await _controller.GetOpenJobRequests(trade);

        // Assert
        _jobRequestServiceMock.Verify(s => s.GetOpenJobRequestsAsync(trade), Times.Once);
    }

    [Fact]
    public async Task GetJobRequest_Found_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var job = new JobRequestDto { Id = jobId, Description = "Test job" };
        _jobRequestServiceMock.Setup(s => s.GetJobRequestByIdAsync(jobId)).ReturnsAsync(job);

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
        _jobRequestServiceMock.Setup(s => s.GetJobRequestByIdAsync(jobId))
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
        _jobRequestServiceMock.Setup(s => s.CreateJobRequestAsync(_userId, request)).ReturnsAsync(jobDto);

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
        _jobRequestServiceMock.Setup(s => s.CreateJobRequestAsync(It.IsAny<Guid>(), It.IsAny<CreateJobRequestDto>()))
            .ReturnsAsync(new JobRequestDto { Id = Guid.NewGuid() });

        // Act
        await _controller.CreateJobRequest(request);

        // Assert
        _jobRequestServiceMock.Verify(s => s.CreateJobRequestAsync(_userId, request), Times.Once);
    }

    [Fact]
    public async Task CreateBid_Success_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var request = new CreateBidRequest { Price = 150m, Message = "I can do this" };
        var jobDto = new JobRequestDto { Id = jobId, BidCount = 1 };
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request)).ReturnsAsync(jobDto);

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
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request))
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
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(jobId, _userId, request))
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
        _jobRequestServiceMock.Setup(s => s.CreateBidAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CreateBidRequest>()))
            .ReturnsAsync(new JobRequestDto { Id = jobId });

        // Act
        await _controller.CreateBid(jobId, request);

        // Assert
        _jobRequestServiceMock.Verify(s => s.CreateBidAsync(jobId, _userId, request), Times.Once);
    }

    [Fact]
    public async Task AcceptBid_Success_ReturnsOk()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        var jobDto = new JobRequestDto { Id = jobId, Status = JobRequestStatus.InProgress };
        _jobRequestServiceMock.Setup(s => s.AcceptBidAsync(jobId, bidId, _userId)).ReturnsAsync(jobDto);

        // Act
        var result = await _controller.AcceptBid(jobId, bidId);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(jobDto);
    }

    [Fact]
    public async Task AcceptBid_UnauthorizedAccessException_ReturnsForbid()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.AcceptBidAsync(jobId, bidId, _userId))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.AcceptBid(jobId, bidId);

        // Assert
        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task AcceptBid_KeyNotFoundException_ReturnsNotFound()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.AcceptBidAsync(jobId, bidId, _userId))
            .ThrowsAsync(new KeyNotFoundException("Bid not found"));

        // Act
        var result = await _controller.AcceptBid(jobId, bidId);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task AcceptBid_UsesUserIdFromClaims()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var bidId = Guid.NewGuid();
        _jobRequestServiceMock.Setup(s => s.AcceptBidAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync(new JobRequestDto { Id = jobId });

        // Act
        await _controller.AcceptBid(jobId, bidId);

        // Assert
        _jobRequestServiceMock.Verify(s => s.AcceptBidAsync(jobId, bidId, _userId), Times.Once);
    }
}
