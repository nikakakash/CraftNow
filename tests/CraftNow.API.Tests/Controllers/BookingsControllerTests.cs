using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class BookingsControllerTests
{
    private readonly Mock<IBookingService> _bookingServiceMock;
    private readonly BookingsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public BookingsControllerTests()
    {
        _bookingServiceMock = new Mock<IBookingService>();
        _controller = new BookingsController(_bookingServiceMock.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task CreateBooking_Success_ReturnsCreatedAtAction()
    {
        // Arrange
        var request = new CreateBookingRequest
        {
            CraftsmanId = Guid.NewGuid(),
            TradeType = TradeType.Plumber,
            Description = "Fix leaking pipe",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };
        var bookingDto = new BookingDto
        {
            Id = Guid.NewGuid(),
            CustomerId = _userId,
            CraftsmanId = request.CraftsmanId,
            Description = request.Description,
            Status = BookingStatus.Pending
        };
        _bookingServiceMock.Setup(s => s.CreateBookingAsync(_userId, request, It.IsAny<CancellationToken>())).ReturnsAsync(bookingDto);

        // Act
        var result = await _controller.CreateBooking(request);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(BookingsController.GetBooking));
        createdResult.Value.Should().BeEquivalentTo(bookingDto);
    }

    [Fact]
    public async Task CreateBooking_ServiceThrows_ReturnsBadRequest()
    {
        // Arrange
        var request = new CreateBookingRequest
        {
            CraftsmanId = Guid.NewGuid(),
            TradeType = TradeType.Electrician,
            Description = "Install outlet",
            PreferredDate = DateTime.UtcNow.AddDays(1)
        };
        _bookingServiceMock.Setup(s => s.CreateBookingAsync(_userId, request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Craftsman not available"));

        // Act
        var result = await _controller.CreateBooking(request);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task CreateBooking_UsesUserIdFromClaims()
    {
        // Arrange
        var request = new CreateBookingRequest
        {
            CraftsmanId = Guid.NewGuid(),
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            PreferredDate = DateTime.UtcNow.AddDays(2)
        };
        _bookingServiceMock.Setup(s => s.CreateBookingAsync(It.IsAny<Guid>(), It.IsAny<CreateBookingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookingDto { Id = Guid.NewGuid() });

        // Act
        await _controller.CreateBooking(request);

        // Assert
        _bookingServiceMock.Verify(s => s.CreateBookingAsync(_userId, request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetBooking_Found_ReturnsOk()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var bookingDto = new BookingDto { Id = bookingId, Description = "Test booking" };
        // Matched on _userId specifically, not It.IsAny — the controller forwarding the
        // caller's id is the whole ownership check, so a test that accepts any viewer
        // would keep passing if that argument were dropped.
        _bookingServiceMock.Setup(s => s.GetBookingByIdAsync(bookingId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(bookingDto);

        // Act
        var result = await _controller.GetBooking(bookingId);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(bookingDto);
    }

    [Fact]
    public async Task GetBooking_NotFound_ReturnsNotFound()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        _bookingServiceMock.Setup(s => s.GetBookingByIdAsync(bookingId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BookingDto?)null);

        // Act
        var result = await _controller.GetBooking(bookingId);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMyBookings_ReturnsOkWithPaginatedResponse()
    {
        // Arrange
        var paged = new PaginatedResponse<BookingDto>
        {
            Items = new List<BookingDto>
            {
                new() { Id = Guid.NewGuid(), CustomerId = _userId },
                new() { Id = Guid.NewGuid(), CustomerId = _userId }
            },
            TotalCount = 2,
            Page = 1,
            PageSize = 20
        };
        _bookingServiceMock.Setup(s => s.GetBookingsForUserAsync(_userId, 1, 20, It.IsAny<CancellationToken>())).ReturnsAsync(paged);

        // Act
        var result = await _controller.GetMyBookings();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<PaginatedResponse<BookingDto>>().Subject;
        returned.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateStatus_Success_ReturnsOk()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var request = new UpdateBookingStatusRequest { Status = BookingStatus.Accepted };
        var updatedBooking = new BookingDto { Id = bookingId, Status = BookingStatus.Accepted };
        _bookingServiceMock.Setup(s => s.UpdateBookingStatusAsync(bookingId, _userId, request.Status, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedBooking);

        // Act
        var result = await _controller.UpdateStatus(bookingId, request);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(updatedBooking);
    }

    [Fact]
    public async Task UpdateStatus_BookingNotFound_ReturnsNotFound()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var request = new UpdateBookingStatusRequest { Status = BookingStatus.Accepted };
        _bookingServiceMock.Setup(s => s.UpdateBookingStatusAsync(bookingId, _userId, request.Status, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("Booking not found"));

        // Act
        var result = await _controller.UpdateStatus(bookingId, request);

        // Assert
        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateStatus_WrongCraftsman_ReturnsForbid()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var request = new UpdateBookingStatusRequest { Status = BookingStatus.Accepted };
        _bookingServiceMock.Setup(s => s.UpdateBookingStatusAsync(bookingId, _userId, request.Status, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.UpdateStatus(bookingId, request);

        // Assert
        result.Result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdateStatus_UsesUserIdFromClaims()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var request = new UpdateBookingStatusRequest { Status = BookingStatus.Completed };
        _bookingServiceMock.Setup(s => s.UpdateBookingStatusAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<BookingStatus>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookingDto { Id = bookingId });

        // Act
        await _controller.UpdateStatus(bookingId, request);

        // Assert
        _bookingServiceMock.Verify(
            s => s.UpdateBookingStatusAsync(bookingId, _userId, request.Status, It.IsAny<CancellationToken>()), Times.Once);
    }
}
