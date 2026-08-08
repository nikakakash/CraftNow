using CraftNow.API.Data;
using CraftNow.API.Infrastructure;
using CraftNow.API.Models;
using CraftNow.API.Models.DTOs.Quotes;
using CraftNow.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class QuoteService : IQuoteService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public QuoteService(ApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<QuoteDto> CreateAsync(Guid craftsmanId, CreateQuoteRequest request, CancellationToken ct = default)
    {
        if (request.LineItems.Count == 0)
            throw new InvalidOperationException("Quote must have at least one line item.");

        var items = request.LineItems.Select(li => new QuoteLineItem
        {
            Description = li.Description,
            UnitPrice = li.UnitPrice,
            Quantity = li.Quantity,
            Total = li.UnitPrice * li.Quantity,
        }).ToList();

        var quote = new Quote
        {
            BookingId = request.BookingId,
            CraftsmanId = craftsmanId,
            Title = request.Title,
            Notes = request.Notes,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? AppConstants.DefaultCurrency : request.Currency,
            ExpiresAt = request.ExpiresAt,
            Total = items.Sum(i => i.Total),
            Status = QuoteStatus.Draft,
            LineItems = items,
        };

        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync(ct);

        return await GetAsync(quote.Id, craftsmanId, ct) ?? throw new InvalidOperationException();
    }

    public async Task<QuoteDto?> GetAsync(Guid quoteId, Guid requestingUserId, CancellationToken ct = default)
    {
        var q = await _db.Quotes
            .Include(x => x.Craftsman)
            .Include(x => x.LineItems)
            .Include(x => x.Booking)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == quoteId, ct);
        if (q is null) return null;

        var isCraftsman = q.CraftsmanId == requestingUserId;
        var isCustomer = q.Booking?.CustomerId == requestingUserId;
        if (!isCraftsman && !isCustomer)
            throw new UnauthorizedAccessException();

        return ToDto(q);
    }

    public async Task<List<QuoteDto>> ListForCraftsmanAsync(
        Guid craftsmanId, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var rows = await _db.Quotes
            .Include(q => q.Craftsman)
            .Include(q => q.LineItems)
            .AsNoTracking()
            .Where(q => q.CraftsmanId == craftsmanId)
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<List<QuoteDto>> ListForCustomerAsync(
        Guid customerId, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var rows = await _db.Quotes
            .Include(q => q.Craftsman)
            .Include(q => q.LineItems)
            .Include(q => q.Booking)
            .AsNoTracking()
            .Where(q => q.Booking != null && q.Booking.CustomerId == customerId && q.Status != QuoteStatus.Draft)
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<QuoteDto> SendAsync(Guid quoteId, Guid craftsmanId, CancellationToken ct = default)
    {
        var q = await _db.Quotes
            .Include(x => x.Booking)
            .FirstOrDefaultAsync(x => x.Id == quoteId, ct)
            ?? throw new KeyNotFoundException("Quote not found.");
        if (q.CraftsmanId != craftsmanId) throw new UnauthorizedAccessException();
        if (!StateMachines.CanTransition(q.Status, QuoteStatus.Sent))
            throw new InvalidOperationException("Only draft quotes can be sent.");

        q.Status = QuoteStatus.Sent;
        q.SentAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        if (q.Booking?.CustomerId is Guid customerId)
        {
            // H6: customer lands on the bookings tab, booking highlighted.
            // No standalone /quotes/[id] page exists — quotes live inside
            // the booking's detail row.
            await _notifications.NotifyAsync(
                userId: customerId,
                type: "quote.sent",
                title: "You received a new quote",
                body: $"{q.Title} — {q.Total} {q.Currency}",
                link: $"/dashboard?tab=bookings&highlight={q.BookingId}",
                metadata: new { quoteId = q.Id, bookingId = q.BookingId, total = q.Total, currency = q.Currency },
                alsoEmail: true);
        }

        return await GetAsync(q.Id, craftsmanId, ct) ?? throw new InvalidOperationException();
    }

    public async Task<QuoteDto> SetStatusAsync(Guid quoteId, Guid requestingUserId, QuoteStatus newStatus, CancellationToken ct = default)
    {
        var q = await _db.Quotes
            .Include(x => x.Booking)
            .FirstOrDefaultAsync(x => x.Id == quoteId, ct)
            ?? throw new KeyNotFoundException("Quote not found.");

        var isCraftsman = q.CraftsmanId == requestingUserId;
        var isCustomer = q.Booking?.CustomerId == requestingUserId;
        if (!isCraftsman && !isCustomer)
            throw new UnauthorizedAccessException();

        if (!StateMachines.CanTransition(q.Status, newStatus))
            throw new InvalidOperationException($"Transition from {q.Status} to {newStatus} is not allowed.");

        switch (newStatus)
        {
            case QuoteStatus.Accepted when isCustomer:
                q.Status = QuoteStatus.Accepted;
                q.AcceptedAt = DateTime.UtcNow;
                await _notifications.NotifyAsync(
                    userId: q.CraftsmanId,
                    type: "quote.accepted",
                    title: "Customer accepted your quote",
                    body: q.Title,
                    link: q.BookingId is Guid bId
                        ? $"/dashboard?tab=orders&highlight={bId}"
                        : "/dashboard",
                    metadata: new { quoteId = q.Id, bookingId = q.BookingId });
                break;
            case QuoteStatus.Rejected when isCustomer:
                q.Status = QuoteStatus.Rejected;
                break;
            case QuoteStatus.Expired when isCraftsman:
                q.Status = QuoteStatus.Expired;
                break;
            default:
                throw new InvalidOperationException($"Transition to {newStatus} not allowed for this user.");
        }

        await _db.SaveChangesAsync(ct);
        return await GetAsync(q.Id, requestingUserId, ct) ?? throw new InvalidOperationException();
    }

    private static QuoteDto ToDto(Quote q) => new()
    {
        Id = q.Id,
        BookingId = q.BookingId,
        CraftsmanId = q.CraftsmanId,
        CraftsmanName = q.Craftsman?.FullName ?? string.Empty,
        Title = q.Title,
        Notes = q.Notes,
        Currency = q.Currency,
        Total = q.Total,
        Status = q.Status,
        CreatedAt = q.CreatedAt,
        SentAt = q.SentAt,
        AcceptedAt = q.AcceptedAt,
        ExpiresAt = q.ExpiresAt,
        LineItems = q.LineItems.Select(li => new QuoteLineItemDto
        {
            Id = li.Id,
            Description = li.Description,
            UnitPrice = li.UnitPrice,
            Quantity = li.Quantity,
            Total = li.Total,
        }).ToList(),
    };
}
