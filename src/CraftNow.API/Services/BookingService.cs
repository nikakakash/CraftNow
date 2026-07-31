using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _db;
    private readonly ICreditService _credits;
    private readonly INotificationService _notifications;

    public BookingService(ApplicationDbContext db, ICreditService credits, INotificationService notifications)
    {
        _db = db;
        _credits = credits;
        _notifications = notifications;
    }

    public async Task<BookingDto> CreateBookingAsync(Guid customerId, CreateBookingRequest request, CancellationToken ct = default)
    {
        // H5 role guards: verify the target before inserting the row. Without
        // these the Booking table can end up with (a) CustomerId == CraftsmanId,
        // (b) Customer as target (Customer-role booking a Customer-role), or
        // (c) a banned craftsman — all of which break the UI and notifications.
        if (request.CraftsmanId == customerId)
            throw new InvalidOperationException("You cannot book yourself.");

        var craftsman = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == request.CraftsmanId, ct)
            ?? throw new KeyNotFoundException("Craftsman not found.");

        if (craftsman.Role != UserRole.Craftsman)
            throw new InvalidOperationException("Target user is not a craftsman.");

        if (craftsman.IsBanned || craftsman.IsDeleted || !craftsman.IsVerified)
            throw new InvalidOperationException("This craftsman is not accepting new bookings.");

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CraftsmanId = request.CraftsmanId,
            TradeType = request.TradeType,
            Description = request.Description,
            // M13: PreferredDate arrives as offset-aware DateTimeOffset; persist
            // the UTC instant. The client's local time is preserved as the offset
            // on the wire, we just normalize to UTC for storage + queries.
            PreferredDate = request.PreferredDate.UtcDateTime,
            Address = request.Address,
            ContactPhone = request.ContactPhone,
            ImageUrls = request.ImageUrls ?? [],
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);

        // H7: craftsman lands on /dashboard?tab=orders&highlight={id}. The old
        // `#booking-{id}` hash anchor pointed at nothing (dashboard doesn't
        // parse it), so clicking the notification just dumped the craftsman
        // on the default tab with no context.
        await _notifications.NotifyAsync(
            userId: request.CraftsmanId,
            type: "booking.created",
            title: "You have a new booking request",
            body: request.Description,
            link: $"/dashboard?tab=orders&highlight={booking.Id}",
            metadata: new { bookingId = booking.Id },
            alsoEmail: true,
            emailSubject: "New booking request on CraftNow");

        return await GetBookingByIdAsync(booking.Id, customerId, ct)
               ?? throw new InvalidOperationException("Failed to create booking.");
    }

    public async Task<BookingDto?> GetBookingByIdAsync(Guid id, Guid viewerId, CancellationToken ct = default)
    {
        var b = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (b is null) return null;

        // Unconditional. `viewerId` used to be nullable with a null default, which meant
        // the shortest way to call this method was also the one that skipped the check.
        // Returning null rather than throwing keeps "not yours" and "doesn't exist"
        // indistinguishable, so this can't be used to probe for valid booking ids.
        if (b.CustomerId != viewerId && b.CraftsmanId != viewerId)
            return null;

        return MapToDto(b);
    }

    public async Task<PaginatedResponse<BookingDto>> GetBookingsForUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .Where(x => x.CustomerId == userId || x.CraftsmanId == userId);

        var totalCount = await query.CountAsync(ct);

        var bookings = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedResponse<BookingDto>
        {
            Items = bookings.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<BookingDto> UpdateBookingStatusAsync(Guid bookingId, Guid craftsmanId, BookingStatus status, CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Craftsman)
            .FirstOrDefaultAsync(x => x.Id == bookingId, ct)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.CraftsmanId != craftsmanId)
            throw new UnauthorizedAccessException("Only the assigned craftsman can update this booking.");

        // Verification gate: unverified craftsmen cannot accept bookings.
        if (status == BookingStatus.Accepted && !booking.Craftsman!.IsVerified)
            throw new InvalidOperationException("Your profile must be verified before you can accept bookings.");

        // M10: reject illegal transitions (e.g. Completed → Pending). Single
        // source of truth in StateMachines; adding a new status semantic only
        // requires a table update there.
        if (!StateMachines.CanTransition(booking.Status, status))
            throw new InvalidOperationException(
                $"Cannot transition booking from {booking.Status} to {status}.");

        // Charge coins when a craftsman accepts — mirrors the offer-accept flow.
        // Must happen before the status change so insufficient coins prevents the accept.
        if (status == BookingStatus.Accepted)
            await _credits.ChargeBookingAcceptAsync(craftsmanId, bookingId, ct);

        booking.Status = status;
        booking.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                "This booking was modified by someone else. Please refresh and try again.");
        }

        var (title, type) = status switch
        {
            BookingStatus.Accepted  => ("Your booking was accepted",  "booking.accepted"),
            BookingStatus.Rejected  => ("Your booking was declined",  "booking.rejected"),
            BookingStatus.Completed => ("Your booking was completed", "booking.completed"),
            BookingStatus.Cancelled => ("Your booking was cancelled", "booking.cancelled"),
            _                       => ("Booking status updated",    "booking.updated"),
        };
        // Customer sees their bookings under /dashboard?tab=bookings.
        await _notifications.NotifyAsync(
            userId: booking.CustomerId,
            type: type,
            title: title,
            body: $"{booking.Craftsman.FullName}: {booking.Description}",
            link: $"/dashboard?tab=bookings&highlight={booking.Id}",
            metadata: new { bookingId = booking.Id, status = (int)status },
            alsoEmail: status is BookingStatus.Accepted or BookingStatus.Completed);

        return MapToDto(booking);
    }

    // Anti-bypass: phone numbers are only revealed once the craftsman accepts.
    // Pending/Rejected/Cancelled bookings hide contact info so a customer
    // cannot create a booking just to harvest a craftsman's phone number.
    private static BookingDto MapToDto(Booking b)
    {
        var revealContact = b.Status is BookingStatus.Accepted or BookingStatus.Completed;
        return new BookingDto
        {
            Id = b.Id,
            CustomerId = b.CustomerId,
            CustomerName = b.Customer.FullName,
            CustomerPhone = revealContact ? (b.Customer.PhoneNumber ?? "") : "",
            CustomerWhatsApp = revealContact ? b.Customer.WhatsAppLink : "",
            CraftsmanId = b.CraftsmanId,
            CraftsmanName = b.Craftsman.FullName,
            CraftsmanPhone = revealContact ? (b.Craftsman.PhoneNumber ?? "") : "",
            CraftsmanWhatsApp = revealContact ? b.Craftsman.WhatsAppLink : "",
            TradeType = b.TradeType,
            Description = b.Description,
            PreferredDate = b.PreferredDate,
            Status = b.Status,
            CreatedAt = b.CreatedAt,
            Address = b.Address,
            ContactPhone = revealContact ? b.ContactPhone : null,
            ImageUrls = b.ImageUrls,
        };
    }
}
