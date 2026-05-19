using CraftNow.API.Models.DTOs.Payments;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public interface IPaymentsService
{
    /// <summary>
    /// Create a new Payment row for a booking and open a checkout with the active provider.
    /// Idempotent: if a non-terminal payment already exists for the booking, it is returned.
    /// </summary>
    Task<PaymentDto> CreateForBookingAsync(Guid requestingUserId, CreatePaymentRequest request, CancellationToken ct = default);

    Task<PaymentDto?> GetAsync(Guid paymentId, Guid requestingUserId, CancellationToken ct = default);
    Task<List<PaymentDto>> ListForBookingAsync(Guid bookingId, Guid requestingUserId, CancellationToken ct = default);
    Task<List<PaymentDto>> ListForUserAsync(Guid userId, int page = 1, int pageSize = 50, CancellationToken ct = default);

    /// <summary>
    /// Request a refund. Admin or the customer who paid can call this.
    /// </summary>
    Task<RefundRequest> RequestRefundAsync(Guid requestingUserId, RefundRequestDto request, CancellationToken ct = default);

    /// <summary>
    /// Webhook entry point — verifies signature via <c>IPaymentGateway</c> and updates the local Payment row.
    /// </summary>
    Task<bool> HandleWebhookAsync(string payload, string signature, CancellationToken ct = default);
}
