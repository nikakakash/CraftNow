using CraftNow.API.Models.DTOs.Credits;

namespace CraftNow.API.Services;

public interface ICreditService
{
    /// <summary>
    /// When true, all jobs are free to view — no credit deduction on unlock.
    /// Controlled by Credits:FreeStage in appsettings.json.
    /// </summary>
    bool IsFreeStage { get; }

    /// <summary>Coins charged when a craftsman accepts a client's offer. 0 in free stage.</summary>
    int OfferAcceptCost { get; }

    /// <summary>
    /// Grants a craftsman their one-time signup coin bonus (Credits:InitialGrant).
    /// Idempotent — a craftsman who already has a balance row is not re-granted.
    /// </summary>
    Task<CreditBalanceDto> GrantSignupCreditsAsync(Guid craftsmanId, CancellationToken ct = default);

    /// <summary>
    /// Charges <see cref="OfferAcceptCost"/> when a craftsman accepts an offer, creating the
    /// <c>JobUnlock</c> contact-reveal marker. Throws if the balance is insufficient.
    /// Idempotent — a job already unlocked for this craftsman is not re-charged. Returns the
    /// remaining balance.
    /// </summary>
    Task<int> ChargeOfferAcceptAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);

    /// <summary>
    /// Charges <see cref="OfferAcceptCost"/> when a craftsman accepts a direct booking.
    /// Same cost as offer acceptance — both represent "accepting a client's request."
    /// Throws if the balance is insufficient. Returns the remaining balance.
    /// </summary>
    Task<int> ChargeBookingAcceptAsync(Guid craftsmanId, Guid bookingId, CancellationToken ct = default);

    Task<CreditBalanceDto> GetBalanceAsync(Guid craftsmanId, CancellationToken ct = default);
    Task<List<CreditTransactionDto>> GetTransactionsAsync(Guid craftsmanId, int page, int pageSize, CancellationToken ct = default);
    Task<PurchaseCreditsResponse> PurchaseCreditsAsync(Guid craftsmanId, PurchaseCreditsRequest request, CancellationToken ct = default);
    Task<bool> HandleCreditPurchaseWebhookAsync(string externalPaymentId, string status, CancellationToken ct = default);

    /// <summary>
    /// Reconciles a pending credit purchase by asking the payment gateway for its current status,
    /// crediting coins if it has been paid. Idempotent (delegates to the webhook handler). Used when
    /// the craftsman returns to the site, so payment completes even if the server callback was missed
    /// (or, in dev, never fires because the gateway can't reach localhost). The caller must own the purchase.
    /// </summary>
    Task<ReconcilePurchaseResponse> ReconcilePurchaseAsync(Guid craftsmanId, Guid purchaseId, CancellationToken ct = default);
    Task<UnlockJobResponse> UnlockJobAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);
    Task<bool> IsJobUnlockedAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);
    Task<List<Guid>> GetUnlockedJobIdsAsync(Guid craftsmanId, IEnumerable<Guid> jobRequestIds, CancellationToken ct = default);
    int CalculateUnlockCost(decimal? budget);
    List<CreditPackInfoDto> GetAvailablePacks();
    Task<CreditBalanceDto> AdminGrantCreditsAsync(Guid adminId, AdminGrantCreditsRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deducts credits from a craftsman's balance. Admin-only. Validates the craftsman
    /// has sufficient balance. Notifies the craftsman via in-app notification + email.
    /// </summary>
    Task<CreditBalanceDto> AdminDeductCreditsAsync(Guid adminId, AdminDeductCreditsRequest request, CancellationToken ct = default);
}
