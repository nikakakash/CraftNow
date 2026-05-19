using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(Guid customerId, CreateBookingRequest request, CancellationToken ct = default);
    Task<BookingDto?> GetBookingByIdAsync(Guid id, Guid? viewerId = null, CancellationToken ct = default);
    Task<PaginatedResponse<BookingDto>> GetBookingsForUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<BookingDto> UpdateBookingStatusAsync(Guid bookingId, Guid craftsmanId, BookingStatus status, CancellationToken ct = default);
}
