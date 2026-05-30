using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models.DTOs.Payments;
using CraftNow.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class PaymentsService : IPaymentsService
{
    private readonly ApplicationDbContext _db;
    private readonly IPaymentGateway _gateway;
    private readonly INotificationService _notifications;
    private readonly ICreditService _creditService;
    private readonly ILogger<PaymentsService> _logger;

    public PaymentsService(
        ApplicationDbContext db,
        IPaymentGateway gateway,
        ILogger<PaymentsService> logger,
        INotificationService notifications,
        ICreditService creditService)
    {
        _db = db;
        _gateway = gateway;
        _logger = logger;
        _notifications = notifications;
        _creditService = creditService;
    }

    public async Task<PaymentDto> CreateForBookingAsync(Guid requestingUserId, CreatePaymentRequest request, CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .FirstOrDefaultAsync(b => b.Id == request.BookingId, ct)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.CustomerId != requestingUserId)
            throw new UnauthorizedAccessException("Only the customer can open a payment for this booking.");

        var existing = await _db.Payments
            .Where(p => p.BookingId == booking.Id && p.Status != PaymentStatus.Failed
                                                  && p.Status != PaymentStatus.Cancelled
                                                  && p.Status != PaymentStatus.Refunded)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (existing is not null)
            return ToDto(existing);

        var checkout = await _gateway.CreateCheckoutAsync(
            bookingId: booking.Id,
            amount: request.Amount,
            currency: request.Currency,
            description: $"CraftNow booking {booking.Id}",
            cancellationToken: ct);

        var payment = new Payment
        {
            BookingId = booking.Id,
            Amount = request.Amount,
            Currency = request.Currency,
            Provider = _gateway.ProviderName,
            ExternalId = checkout.ProviderTransactionId,
            CheckoutUrl = checkout.CheckoutUrl,
            Status = checkout.RequiresAction ? PaymentStatus.Pending : PaymentStatus.PayInPerson,
        };
        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Payment {PaymentId} created for booking {BookingId} via {Provider}. RequiresAction={RequiresAction}",
            payment.Id, booking.Id, _gateway.ProviderName, checkout.RequiresAction);

        return ToDto(payment);
    }

    public async Task<PaymentDto?> GetAsync(Guid paymentId, Guid requestingUserId, CancellationToken ct = default)
    {
        var payment = await _db.Payments
            .Include(p => p.Booking)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);
        if (payment is null) return null;
        if (payment.Booking is null) return null;
        if (payment.Booking.CustomerId != requestingUserId && payment.Booking.CraftsmanId != requestingUserId)
            throw new UnauthorizedAccessException();
        return ToDto(payment);
    }

    public async Task<List<PaymentDto>> ListForBookingAsync(Guid bookingId, Guid requestingUserId, CancellationToken ct = default)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return [];
        if (booking.CustomerId != requestingUserId && booking.CraftsmanId != requestingUserId)
            throw new UnauthorizedAccessException();

        var rows = await _db.Payments
            .Where(p => p.BookingId == bookingId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<List<PaymentDto>> ListForUserAsync(Guid userId, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var rows = await _db.Payments
            .Include(p => p.Booking)
            .Where(p => p.Booking != null &&
                        (p.Booking.CustomerId == userId || p.Booking.CraftsmanId == userId))
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<RefundRequest> RequestRefundAsync(Guid requestingUserId, RefundRequestDto request, CancellationToken ct = default)
    {
        var payment = await _db.Payments
            .Include(p => p.Booking)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId, ct)
            ?? throw new KeyNotFoundException("Payment not found.");

        if (payment.Booking?.CustomerId != requestingUserId)
            throw new UnauthorizedAccessException("Only the paying customer can request a refund.");

        if (payment.Status != PaymentStatus.Paid)
            throw new InvalidOperationException("Only paid payments can be refunded.");

        if (request.Amount > payment.Amount)
            throw new InvalidOperationException("Refund amount cannot exceed the original payment.");

        var refund = new RefundRequest
        {
            PaymentId = payment.Id,
            Amount = request.Amount,
            Reason = request.Reason,
            Status = RefundStatus.Pending,
        };
        _db.RefundRequests.Add(refund);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Refund {RefundId} requested for payment {PaymentId} ({Amount} {Currency})",
            refund.Id, payment.Id, request.Amount, payment.Currency);

        if (payment.Booking is not null)
        {
            // H7: craftsman lands on their Orders tab with the booking highlighted.
            await _notifications.NotifyAsync(
                userId: payment.Booking.CraftsmanId,
                type: "payment.refund-requested",
                title: "Refund requested by customer",
                body: request.Reason,
                link: $"/dashboard?tab=orders&highlight={payment.BookingId}",
                metadata: new { paymentId = payment.Id, refundId = refund.Id, amount = request.Amount });
        }

        return refund;
    }

    public async Task<bool> HandleWebhookAsync(string payload, string signature, CancellationToken ct = default)
    {
        var evt = await _gateway.HandleWebhookAsync(payload, signature, ct);
        if (evt is null)
        {
            _logger.LogWarning("Webhook rejected: invalid signature or unsupported payload.");
            return false;
        }

        var payment = await _db.Payments
            .Include(p => p.Booking)
            .FirstOrDefaultAsync(p => p.ExternalId == evt.ProviderTransactionId, ct);
        if (payment is null)
        {
            // No matching Payment row — try credit purchases (same gateway, different entity).
            var creditHandled = await _creditService.HandleCreditPurchaseWebhookAsync(
                evt.ProviderTransactionId, evt.Status, ct);
            if (creditHandled)
            {
                _logger.LogInformation("Webhook for credit purchase {ExternalId} handled successfully.", evt.ProviderTransactionId);
                return true;
            }

            _logger.LogWarning("Webhook {Type} for unknown transaction {ExternalId}", evt.Type, evt.ProviderTransactionId);
            return false;
        }

        var newStatus = evt.Status.ToLowerInvariant() switch
        {
            "paid" or "success" or "captured" => PaymentStatus.Paid,
            "failed" or "error" => PaymentStatus.Failed,
            "cancelled" or "canceled" => PaymentStatus.Cancelled,
            "refunded" => PaymentStatus.Refunded,
            _ => payment.Status
        };

        if (newStatus == payment.Status) return true;

        payment.Status = newStatus;
        if (newStatus == PaymentStatus.Paid) payment.PaidAt = DateTime.UtcNow;
        if (newStatus == PaymentStatus.Refunded) payment.RefundedAt = DateTime.UtcNow;
        if (newStatus == PaymentStatus.Failed) payment.ErrorMessage = evt.Status;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another webhook already processed this status change — safe to skip.
            _logger.LogInformation("Duplicate webhook detected for payment {PaymentId}, skipping.", payment.Id);
            return true;
        }

        _logger.LogInformation("Payment {PaymentId} status updated to {Status} via webhook.", payment.Id, newStatus);

        if (payment.Booking is not null && newStatus == PaymentStatus.Paid)
        {
            await _notifications.NotifyAsync(
                userId: payment.Booking.CustomerId,
                type: "payment.paid",
                title: "Payment confirmed",
                body: $"{payment.Amount} {payment.Currency}",
                link: $"/dashboard?tab=bookings&highlight={payment.BookingId}",
                metadata: new { paymentId = payment.Id, bookingId = payment.BookingId },
                alsoEmail: true,
                emailSubject: "CraftNow — payment confirmed");

            await _notifications.NotifyAsync(
                userId: payment.Booking.CraftsmanId,
                type: "payment.paid",
                title: "Customer paid",
                body: $"{payment.Amount} {payment.Currency}",
                link: $"/dashboard?tab=orders&highlight={payment.BookingId}",
                metadata: new { paymentId = payment.Id, bookingId = payment.BookingId });
        }

        return true;
    }

    private static PaymentDto ToDto(Payment p) => new()
    {
        Id = p.Id,
        BookingId = p.BookingId,
        Amount = p.Amount,
        Currency = p.Currency,
        Provider = p.Provider,
        ExternalId = p.ExternalId,
        CheckoutUrl = p.CheckoutUrl,
        Status = p.Status,
        ErrorMessage = p.ErrorMessage,
        CreatedAt = p.CreatedAt,
        PaidAt = p.PaidAt,
        RefundedAt = p.RefundedAt,
    };
}
