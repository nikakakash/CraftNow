using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(Guid customerId, CreateBookingRequest request);
    Task<BookingDto?> GetBookingByIdAsync(Guid id);
    Task<List<BookingDto>> GetBookingsForUserAsync(Guid userId);
    Task<BookingDto> UpdateBookingStatusAsync(Guid bookingId, Guid craftsmanId, BookingStatus status);
}
