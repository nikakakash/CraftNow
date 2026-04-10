using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _db;

    public BookingService(ApplicationDbContext db) => _db = db;

    public async Task<BookingDto> CreateBookingAsync(Guid customerId, CreateBookingRequest request)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CraftsmanId = request.CraftsmanId,
            TradeType = request.TradeType,
            Description = request.Description,
            PreferredDate = DateTime.SpecifyKind(request.PreferredDate, DateTimeKind.Utc),
            Address = request.Address,
            ContactPhone = request.ContactPhone,
            ImageUrls = request.ImageUrls ?? [],
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        return await GetBookingByIdAsync(booking.Id)
               ?? throw new InvalidOperationException("Failed to create booking.");
    }

    public async Task<BookingDto?> GetBookingByIdAsync(Guid id)
    {
        var b = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (b is null) return null;

        return MapToDto(b);
    }

    public async Task<List<BookingDto>> GetBookingsForUserAsync(Guid userId)
    {
        var bookings = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .Where(x => x.CustomerId == userId || x.CraftsmanId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return bookings.Select(MapToDto).ToList();
    }

    public async Task<BookingDto> UpdateBookingStatusAsync(Guid bookingId, Guid craftsmanId, BookingStatus status)
    {
        var booking = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == bookingId)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.CraftsmanId != craftsmanId)
            throw new UnauthorizedAccessException("Only the assigned craftsman can update this booking.");

        booking.Status = status;
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return MapToDto(booking);
    }

    private static BookingDto MapToDto(Booking b) => new()
    {
        Id = b.Id,
        CustomerId = b.CustomerId,
        CustomerName = b.Customer.FullName,
        CustomerPhone = b.Customer.PhoneNumber ?? "",
        CustomerWhatsApp = b.Customer.WhatsAppLink,
        CraftsmanId = b.CraftsmanId,
        CraftsmanName = b.Craftsman.FullName,
        CraftsmanPhone = b.Craftsman.PhoneNumber ?? "",
        CraftsmanWhatsApp = b.Craftsman.WhatsAppLink,
        TradeType = b.TradeType,
        Description = b.Description,
        PreferredDate = b.PreferredDate,
        Status = b.Status,
        CreatedAt = b.CreatedAt,
        Address = b.Address,
        ContactPhone = b.ContactPhone,
        ImageUrls = b.ImageUrls,
    };
}
