using CraftNow.API.Models.DTOs.Credits;

namespace CraftNow.API.Services;

public interface ICreditService
{
    /// <summary>
    /// When true, all jobs are free to view — no credit deduction on unlock.
    /// Controlled by Credits:FreeStage in appsettings.json.
    /// </summary>
    bool IsFreeStage { get; }

    /// <summary>
    /// Coins charged for the cheapest kind of accept — a job with no budget, or one under
    /// ₾100, and every direct booking. 0 in free stage.
    /// <para>
    /// This is NOT the cost of accepting an arbitrary job offer: that is value-scaled by the
    /// job's budget (<see cref="CalculateUnlockCost"/>) and is served per-job on
    /// <c>JobRequestDto.AcceptCost</c>. Never use this as a client-side affordability check
    /// for an offer — doing so is what let a craftsman who could afford a job be told to buy
    /// more coins.
    /// </para>
    /// </summary>
    int BaseAcceptCost { get; }

    /// <summary>
    /// Coins charged at the top budget tier. 0 in free stage. Exists so the UI can show a live
    /// "costs between X and Y coins" range without hardcoding the tier table.
    /// </summary>
    int MaxAcceptCost { get; }

    /// <summary>
    /// Grants a craftsman their one-time signup coin bonus (Credits:InitialGrant).
    /// Idempotent — a craftsman who already has a balance row is not re-granted.
    /// </summary>
    Task<CreditBalanceDto> GrantSignupCreditsAsync(Guid craftsmanId, CancellationToken ct = default);

    /// <summary>
    /// Charges <see cref="CalculateUnlockCost"/> for the job's budget when a craftsman accepts
    /// an offer, creating the <c>JobUnlock</c> contact-reveal marker. Throws if the balance is
    /// insufficient. Idempotent — a job already unlocked for this craftsman is not re-charged.
    /// Returns the remaining balance.
    /// </summary>
    Task<int> ChargeOfferAcceptAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);

    /// <summary>
    /// Charges <see cref="BaseAcceptCost"/> when a craftsman accepts a direct booking.
    /// Direct bookings carry no stated budget, so they always fall in the base tier.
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
