using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(Guid customerId, CreateBookingRequest request, CancellationToken ct = default);
    /// <summary>
    /// Returns the booking only if <paramref name="viewerId"/> is its customer or its
    /// craftsman; null otherwise (indistinguishable from "not found", by design).
    /// <paramref name="viewerId"/> is deliberately required — there is no database-level
    /// backstop for ownership, so it must not be possible to omit the check by accident.
    /// </summary>
    Task<BookingDto?> GetBookingByIdAsync(Guid id, Guid viewerId, CancellationToken ct = default);
    Task<PaginatedResponse<BookingDto>> GetBookingsForUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<BookingDto> UpdateBookingStatusAsync(Guid bookingId, Guid craftsmanId, BookingStatus status, CancellationToken ct = default);
}
