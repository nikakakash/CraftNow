using CraftNow.API.Models.DTOs.Credits;

namespace CraftNow.API.Services;

public interface ICreditService
{
    /// <summary>
    /// When true, all jobs are free to view — no credit deduction on unlock.
    /// Controlled by Credits:FreeStage in appsettings.json.
    /// </summary>
    bool IsFreeStage { get; }

    Task<CreditBalanceDto> GetBalanceAsync(Guid craftsmanId, CancellationToken ct = default);
    Task<List<CreditTransactionDto>> GetTransactionsAsync(Guid craftsmanId, int page, int pageSize, CancellationToken ct = default);
    Task<PurchaseCreditsResponse> PurchaseCreditsAsync(Guid craftsmanId, PurchaseCreditsRequest request, CancellationToken ct = default);
    Task<bool> HandleCreditPurchaseWebhookAsync(string externalPaymentId, string status, CancellationToken ct = default);
    Task<UnlockJobResponse> UnlockJobAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);
    Task<bool> IsJobUnlockedAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default);
    Task<List<Guid>> GetUnlockedJobIdsAsync(Guid craftsmanId, IEnumerable<Guid> jobRequestIds, CancellationToken ct = default);
    int CalculateUnlockCost(decimal? budget);
    List<CreditPackInfoDto> GetAvailablePacks();
    Task<CreditBalanceDto> AdminGrantCreditsAsync(Guid adminId, AdminGrantCreditsRequest request, CancellationToken ct = default);
}
