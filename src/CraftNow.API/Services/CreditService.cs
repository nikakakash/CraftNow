using System.Data;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models;
using CraftNow.API.Models.DTOs.Credits;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class CreditService : ICreditService
{
    private readonly ApplicationDbContext _db;
    private readonly IPaymentGateway _gateway;
    private readonly INotificationService _notifications;
    private readonly ILogger<CreditService> _logger;
    private readonly bool _freeStage;
    private readonly int _initialGrant;
    private readonly int _offerAcceptCost;
    private readonly List<CreditPackInfoDto> _packs;

    public CreditService(
        ApplicationDbContext db,
        IPaymentGateway gateway,
        INotificationService notifications,
        ILogger<CreditService> logger,
        IConfiguration configuration)
    {
        _db = db;
        _gateway = gateway;
        _notifications = notifications;
        _logger = logger;
        _freeStage = configuration.GetValue<bool>("Credits:FreeStage");
        _initialGrant = configuration.GetValue<int?>("Credits:InitialGrant") ?? 7;
        _offerAcceptCost = configuration.GetValue<int?>("Credits:OfferAcceptCost") ?? 4;

        var packConfigs = configuration.GetSection("Credits:Packs").Get<List<CreditPackConfig>>();
        _packs = packConfigs?.Count > 0
            ? packConfigs.Select(p => new CreditPackInfoDto
            {
                Pack = Enum.Parse<CreditPackType>(p.Type, ignoreCase: true),
                Name = p.Name ?? p.Type,
                PriceGel = p.PriceGel,
                Credits = p.Credits,
                PerCredit = Math.Round(p.PriceGel / p.Credits, 2),
            }).ToList()
            : DefaultPacks();
    }

    private static List<CreditPackInfoDto> DefaultPacks() =>
    [
        new() { Pack = CreditPackType.Starter,  Name = "Starter",  PriceGel = 20,  Credits = 15,  PerCredit = 1.33m },
        new() { Pack = CreditPackType.Standard, Name = "Standard", PriceGel = 55,  Credits = 45,  PerCredit = 1.22m },
        new() { Pack = CreditPackType.Pro,      Name = "Pro",      PriceGel = 110, Credits = 100, PerCredit = 1.10m },
    ];

    private sealed class CreditPackConfig
    {
        public string Type { get; set; } = string.Empty;
        public string? Name { get; set; }
        public decimal PriceGel { get; set; }
        public int Credits { get; set; }
    }

    /// <inheritdoc />
    public bool IsFreeStage => _freeStage;

    /// <inheritdoc />
    public int OfferAcceptCost => _freeStage ? 0 : _offerAcceptCost;

    // ── Signup grant ─────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<CreditBalanceDto> GrantSignupCreditsAsync(Guid craftsmanId, CancellationToken ct = default)
    {
        // Idempotent: check for an existing SignupGrant *transaction* rather than
        // a CreditBalance row — GetOrCreateBalanceAsync can create a zero-balance
        // row before the admin approves (e.g. if the craftsman views the Credits
        // tab while pending), which would cause the old row-existence check to
        // silently skip the grant.
        var alreadyGranted = await _db.CreditTransactions
            .AnyAsync(t => t.CraftsmanId == craftsmanId && t.Type == CreditTransactionType.SignupGrant, ct);
        if (alreadyGranted)
        {
            var existing = await GetOrCreateBalanceAsync(craftsmanId, ct);
            return new CreditBalanceDto { Balance = existing.Balance, UpdatedAt = existing.UpdatedAt, FreeStage = _freeStage };
        }

        var grant = _initialGrant;
        var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
        balance.Balance += grant;
        balance.UpdatedAt = DateTime.UtcNow;

        _db.CreditTransactions.Add(new CreditTransaction
        {
            CraftsmanId = craftsmanId,
            Amount = grant,
            BalanceAfter = balance.Balance,
            Type = CreditTransactionType.SignupGrant,
            Description = $"Welcome bonus: {grant} free coins",
        });
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Granted {Grant} signup coins to craftsman {CraftsmanId}.", grant, craftsmanId);
        return new CreditBalanceDto { Balance = balance.Balance, UpdatedAt = balance.UpdatedAt, FreeStage = _freeStage };
    }

    // ── Offer accept: charge + unlock contact ────────────────────────────

    /// <inheritdoc />
    public async Task<int> ChargeOfferAcceptAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default)
    {
        // Value-scaled: the cost depends on the job's budget (0 in free stage).
        var budget = await _db.JobRequests
            .Where(j => j.Id == jobRequestId)
            .Select(j => j.Budget)
            .FirstOrDefaultAsync(ct);
        var cost = CalculateUnlockCost(budget);

        // Idempotent: deal already sealed (JobUnlock exists) — return current balance, no re-charge.
        var alreadyUnlocked = await _db.JobUnlocks
            .AnyAsync(u => u.CraftsmanId == craftsmanId && u.JobRequestId == jobRequestId, ct);
        if (alreadyUnlocked)
        {
            var current = await GetOrCreateBalanceAsync(craftsmanId, ct);
            return current.Balance;
        }

        // Serializable tx + [ConcurrencyCheck] on CreditBalance.Balance prevents a
        // double-spend if the craftsman somehow accepts two offers concurrently.
        // Mirrors UnlockJobAsync. InMemory (tests) has no transactions — guard with IsRelational().
        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        try
        {
            var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
            if (cost > 0 && balance.Balance < cost)
                throw new InvalidOperationException($"Insufficient coins. You need {cost} coins but have {balance.Balance}.");

            balance.Balance -= cost;
            balance.UpdatedAt = DateTime.UtcNow;

            _db.JobUnlocks.Add(new JobUnlock
            {
                CraftsmanId = craftsmanId,
                JobRequestId = jobRequestId,
                CreditsSpent = cost,
            });

            if (cost > 0)
            {
                _db.CreditTransactions.Add(new CreditTransaction
                {
                    CraftsmanId = craftsmanId,
                    Amount = -cost,
                    BalanceAfter = balance.Balance,
                    Type = CreditTransactionType.OfferAccepted,
                    ReferenceId = jobRequestId.ToString(),
                    Description = "Accepted offer — client contact unlocked",
                });
            }

            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _logger.LogInformation(
                "Craftsman {CraftsmanId} accepted offer on job {JobRequestId}: -{Cost} coins. Remaining: {Balance}",
                craftsmanId, jobRequestId, cost, balance.Balance);

            return balance.Balance;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    // ── Booking accept: charge coins (same cost as offer accept) ───────

    /// <inheritdoc />
    public async Task<int> ChargeBookingAcceptAsync(Guid craftsmanId, Guid bookingId, CancellationToken ct = default)
    {
        // Direct bookings carry no stated budget, so they fall into the base tier (0 in free stage).
        var cost = CalculateUnlockCost(null);

        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        try
        {
            var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
            if (cost > 0 && balance.Balance < cost)
                throw new InvalidOperationException($"Insufficient coins. You need {cost} coins but have {balance.Balance}.");

            balance.Balance -= cost;
            balance.UpdatedAt = DateTime.UtcNow;

            if (cost > 0)
            {
                _db.CreditTransactions.Add(new CreditTransaction
                {
                    CraftsmanId = craftsmanId,
                    Amount = -cost,
                    BalanceAfter = balance.Balance,
                    Type = CreditTransactionType.BookingAccepted,
                    ReferenceId = bookingId.ToString(),
                    Description = "Accepted direct booking — client contact unlocked",
                });
            }

            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _logger.LogInformation(
                "Craftsman {CraftsmanId} accepted booking {BookingId}: -{Cost} coins. Remaining: {Balance}",
                craftsmanId, bookingId, cost, balance.Balance);

            return balance.Balance;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    // ── Balance ──────────────────────────────────────────────────────────

    public async Task<CreditBalanceDto> GetBalanceAsync(Guid craftsmanId, CancellationToken ct = default)
    {
        var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
        return new CreditBalanceDto { Balance = balance.Balance, UpdatedAt = balance.UpdatedAt, FreeStage = _freeStage, OfferAcceptCost = OfferAcceptCost };
    }

    // ── Transactions ─────────────────────────────────────────────────────

    public async Task<List<CreditTransactionDto>> GetTransactionsAsync(Guid craftsmanId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var rows = await _db.CreditTransactions
            .Where(t => t.CraftsmanId == craftsmanId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return rows.Select(t => new CreditTransactionDto
        {
            Id = t.Id,
            Amount = t.Amount,
            BalanceAfter = t.BalanceAfter,
            Type = t.Type,
            TypeText = t.Type.ToString(),
            ReferenceId = t.ReferenceId,
            Description = t.Description,
            CreatedAt = t.CreatedAt,
        }).ToList();
    }

    // ── Purchase credits ─────────────────────────────────────────────────

    public List<CreditPackInfoDto> GetAvailablePacks() => _packs;

    public async Task<PurchaseCreditsResponse> PurchaseCreditsAsync(Guid craftsmanId, PurchaseCreditsRequest request, CancellationToken ct = default)
    {
        var packInfo = GetAvailablePacks().FirstOrDefault(p => p.Pack == request.Pack)
            ?? throw new InvalidOperationException("Invalid credit pack.");

        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsmanId,
            Pack = request.Pack,
            CreditsGranted = packInfo.Credits,
            AmountGel = packInfo.PriceGel,
            Status = CreditPurchaseStatus.Pending,
        };
        _db.CreditPurchases.Add(purchase);
        await _db.SaveChangesAsync(ct);

        // Use the existing payment gateway — pass CreditPurchase.Id as the bookingId
        // (the gateway only uses it for shop_order_id).
        var checkout = await _gateway.CreateCheckoutAsync(
            bookingId: purchase.Id,
            amount: packInfo.PriceGel,
            currency: AppConstants.DefaultCurrency,
            description: $"CraftNow credit pack: {packInfo.Name} ({packInfo.Credits} credits)",
            cancellationToken: ct);

        purchase.ExternalPaymentId = checkout.ProviderTransactionId;
        purchase.CheckoutUrl = checkout.CheckoutUrl;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Credit purchase {PurchaseId} created for craftsman {CraftsmanId}: {Pack} ({Credits} credits, {Amount} GEL)",
            purchase.Id, craftsmanId, request.Pack, packInfo.Credits, packInfo.PriceGel);

        return new PurchaseCreditsResponse
        {
            PurchaseId = purchase.Id,
            CheckoutUrl = checkout.CheckoutUrl,
            RequiresPayment = checkout.RequiresAction,
        };
    }

    // ── Webhook: credit purchase paid ────────────────────────────────────

    public async Task<bool> HandleCreditPurchaseWebhookAsync(string externalPaymentId, string status, CancellationToken ct = default)
    {
        var purchase = await _db.CreditPurchases
            .FirstOrDefaultAsync(p => p.ExternalPaymentId == externalPaymentId, ct);

        if (purchase is null) return false;

        if (purchase.Status == CreditPurchaseStatus.Paid)
        {
            _logger.LogInformation("Credit purchase {PurchaseId} already paid — skipping duplicate webhook.", purchase.Id);
            return true; // idempotent
        }

        var normalizedStatus = status.ToLowerInvariant();
        if (normalizedStatus is "success" or "paid" or "captured")
        {
            var useTransaction = _db.Database.IsRelational();
            var tx = useTransaction
                ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                : null;
            try
            {
                purchase.Status = CreditPurchaseStatus.Paid;
                purchase.PaidAt = DateTime.UtcNow;

                var balance = await GetOrCreateBalanceAsync(purchase.CraftsmanId, ct);
                balance.Balance += purchase.CreditsGranted;
                balance.UpdatedAt = DateTime.UtcNow;

                _db.CreditTransactions.Add(new CreditTransaction
                {
                    CraftsmanId = purchase.CraftsmanId,
                    Amount = purchase.CreditsGranted,
                    BalanceAfter = balance.Balance,
                    Type = CreditTransactionType.Purchase,
                    ReferenceId = purchase.Id.ToString(),
                    Description = $"Purchased {purchase.Pack} pack ({purchase.CreditsGranted} credits)",
                });

                await _db.SaveChangesAsync(ct);
                if (tx is not null) await tx.CommitAsync(ct);

                _logger.LogInformation(
                    "Credit purchase {PurchaseId} paid: +{Credits} credits for craftsman {CraftsmanId}. New balance: {Balance}",
                    purchase.Id, purchase.CreditsGranted, purchase.CraftsmanId, balance.Balance);
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        }
        else if (normalizedStatus is "error" or "failed")
        {
            purchase.Status = CreditPurchaseStatus.Failed;
            await _db.SaveChangesAsync(ct);

            _logger.LogWarning("Credit purchase {PurchaseId} failed for craftsman {CraftsmanId}.", purchase.Id, purchase.CraftsmanId);
        }

        return true;
    }

    // ── Reconcile on return ──────────────────────────────────────────────

    public async Task<ReconcilePurchaseResponse> ReconcilePurchaseAsync(Guid craftsmanId, Guid purchaseId, CancellationToken ct = default)
    {
        var purchase = await _db.CreditPurchases.FirstOrDefaultAsync(p => p.Id == purchaseId, ct)
            ?? throw new KeyNotFoundException("Purchase not found.");

        if (purchase.CraftsmanId != craftsmanId)
            throw new UnauthorizedAccessException("This purchase belongs to another craftsman.");

        // Not yet resolved — ask the gateway for the live status and let the (idempotent)
        // webhook handler credit coins if it has been approved.
        if (purchase.Status == CreditPurchaseStatus.Pending)
        {
            var evt = await _gateway.GetStatusAsync(purchase.Id.ToString(), ct);
            if (evt is not null && evt.Status is "success" or "failed")
            {
                await HandleCreditPurchaseWebhookAsync(
                    purchase.ExternalPaymentId ?? purchase.Id.ToString(), evt.Status, ct);
            }
        }

        var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
        return new ReconcilePurchaseResponse
        {
            PurchaseId = purchase.Id,
            Status = purchase.Status switch
            {
                CreditPurchaseStatus.Paid => "paid",
                CreditPurchaseStatus.Failed => "failed",
                _ => "pending",
            },
            Balance = balance.Balance,
            CreditsGranted = purchase.Status == CreditPurchaseStatus.Paid ? purchase.CreditsGranted : 0,
        };
    }

    // ── Unlock job ───────────────────────────────────────────────────────

    public async Task<UnlockJobResponse> UnlockJobAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default)
    {
        // Idempotent: if already unlocked, return without charging
        var existingUnlock = await _db.JobUnlocks
            .FirstOrDefaultAsync(u => u.CraftsmanId == craftsmanId && u.JobRequestId == jobRequestId, ct);

        if (existingUnlock is not null)
        {
            var job = await _db.JobRequests
                .Include(j => j.Customer)
                .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
                .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
                ?? throw new KeyNotFoundException("Job request not found.");

            var bal = await GetOrCreateBalanceAsync(craftsmanId, ct);

            return new UnlockJobResponse
            {
                AlreadyUnlocked = true,
                CreditsSpent = 0,
                RemainingBalance = bal.Balance,
                Job = MapToFullDto(job),
            };
        }

        // Load job
        var jobRequest = await _db.JobRequests
            .Include(j => j.Customer)
            .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
            .FirstOrDefaultAsync(j => j.Id == jobRequestId, ct)
            ?? throw new KeyNotFoundException("Job request not found.");

        var cost = CalculateUnlockCost(jobRequest.Budget);

        // Free stage: create unlock record without charging credits
        if (_freeStage)
        {
            var freeUnlock = new JobUnlock
            {
                CraftsmanId = craftsmanId,
                JobRequestId = jobRequestId,
                CreditsSpent = 0,
            };
            _db.JobUnlocks.Add(freeUnlock);
            await _db.SaveChangesAsync(ct);

            var bal = await GetOrCreateBalanceAsync(craftsmanId, ct);
            return new UnlockJobResponse
            {
                AlreadyUnlocked = false,
                CreditsSpent = 0,
                RemainingBalance = bal.Balance,
                Job = MapToFullDto(jobRequest),
            };
        }

        // Serializable transaction prevents double-spend: two concurrent
        // requests that both pass the balance check before either commits.
        // The [ConcurrencyCheck] on CreditBalance.Balance is a second safety
        // net — EF will throw DbUpdateConcurrencyException if the row changed
        // between read and write even without the explicit transaction.
        // InMemory provider (used in tests) doesn't support transactions —
        // guard with IsRelational().
        // InMemory provider (used in tests) doesn't support transactions.
        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        try
        {
            // Check balance
            var balance = await GetOrCreateBalanceAsync(craftsmanId, ct);
            if (balance.Balance < cost)
                throw new InvalidOperationException($"Insufficient credits. You need {cost} credits but have {balance.Balance}.");

            // Deduct
            balance.Balance -= cost;
            balance.UpdatedAt = DateTime.UtcNow;

            // Create unlock record
            var unlock = new JobUnlock
            {
                CraftsmanId = craftsmanId,
                JobRequestId = jobRequestId,
                CreditsSpent = cost,
            };
            _db.JobUnlocks.Add(unlock);

            // Audit log
            _db.CreditTransactions.Add(new CreditTransaction
            {
                CraftsmanId = craftsmanId,
                Amount = -cost,
                BalanceAfter = balance.Balance,
                Type = CreditTransactionType.Unlock,
                ReferenceId = jobRequestId.ToString(),
                Description = $"Unlocked job: {jobRequest.SubCategory ?? jobRequest.TradeType.ToString()}",
            });

            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _logger.LogInformation(
                "Craftsman {CraftsmanId} unlocked job {JobRequestId} for {Cost} credits. Remaining: {Balance}",
                craftsmanId, jobRequestId, cost, balance.Balance);

            return new UnlockJobResponse
            {
                AlreadyUnlocked = false,
                CreditsSpent = cost,
                RemainingBalance = balance.Balance,
                Job = MapToFullDto(jobRequest),
            };
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    public async Task<bool> IsJobUnlockedAsync(Guid craftsmanId, Guid jobRequestId, CancellationToken ct = default)
    {
        if (_freeStage) return true;

        return await _db.JobUnlocks
            .AnyAsync(u => u.CraftsmanId == craftsmanId && u.JobRequestId == jobRequestId, ct);
    }

    public async Task<List<Guid>> GetUnlockedJobIdsAsync(Guid craftsmanId, IEnumerable<Guid> jobRequestIds, CancellationToken ct = default)
    {
        var ids = jobRequestIds.ToList();
        if (ids.Count == 0) return [];

        if (_freeStage) return ids;

        return await _db.JobUnlocks
            .Where(u => u.CraftsmanId == craftsmanId && ids.Contains(u.JobRequestId))
            .Select(u => u.JobRequestId)
            .ToListAsync(ct);
    }

    // ── Unlock cost calculation ──────────────────────────────────────────

    public int CalculateUnlockCost(decimal? budget)
    {
        if (_freeStage) return 0;
        // Value-scaled accept cost. A null budget (e.g. a direct booking with no stated
        // budget) falls into the base tier. Tiers are tuned in tandem with coin pack pricing.
        if (budget is null or < 100) return 2;
        if (budget < 300) return 3;
        if (budget < 800) return 4;
        return 6;
    }

    // ── Admin: grant credits ─────────────────────────────────────────────

    public async Task<CreditBalanceDto> AdminGrantCreditsAsync(Guid adminId, AdminGrantCreditsRequest request, CancellationToken ct = default)
    {
        // Defense-in-depth: DTO has [Range(1,1000)] but guard here too in
        // case the method is called from code that bypasses model validation.
        if (request.Credits <= 0)
            throw new InvalidOperationException("Credits must be positive.");

        // InMemory provider (used in tests) doesn't support transactions.
        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var balance = await GetOrCreateBalanceAsync(request.CraftsmanId, ct);
            balance.Balance += request.Credits;
            balance.UpdatedAt = DateTime.UtcNow;

            _db.CreditTransactions.Add(new CreditTransaction
            {
                CraftsmanId = request.CraftsmanId,
                Amount = request.Credits,
                BalanceAfter = balance.Balance,
                Type = CreditTransactionType.AdminGrant,
                ReferenceId = adminId.ToString(),
                Description = request.Reason ?? "Admin credit grant",
            });

            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _logger.LogInformation(
                "Admin {AdminId} granted {Credits} credits to craftsman {CraftsmanId}. New balance: {Balance}",
                adminId, request.Credits, request.CraftsmanId, balance.Balance);

            // Notify the craftsman — in-app (real-time via SignalR) + email.
            await _notifications.NotifyAsync(
                userId: request.CraftsmanId,
                type: "credit.grant",
                title: $"You received {request.Credits} coins!",
                body: request.Reason ?? "Admin credit grant",
                link: "/dashboard?tab=credits",
                alsoEmail: true,
                ct: ct);

            return new CreditBalanceDto { Balance = balance.Balance, UpdatedAt = balance.UpdatedAt };
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Credit balance was modified concurrently. Please retry.");
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    // ── Admin deduct ────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<CreditBalanceDto> AdminDeductCreditsAsync(Guid adminId, AdminDeductCreditsRequest request, CancellationToken ct = default)
    {
        if (request.Credits <= 0)
            throw new InvalidOperationException("Credits must be positive.");

        var useTransaction = _db.Database.IsRelational();
        var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var balance = await GetOrCreateBalanceAsync(request.CraftsmanId, ct);

            if (balance.Balance < request.Credits)
                throw new InvalidOperationException(
                    $"Cannot deduct {request.Credits} coins — craftsman only has {balance.Balance}.");

            balance.Balance -= request.Credits;
            balance.UpdatedAt = DateTime.UtcNow;

            _db.CreditTransactions.Add(new CreditTransaction
            {
                CraftsmanId = request.CraftsmanId,
                Amount = -request.Credits,
                BalanceAfter = balance.Balance,
                Type = CreditTransactionType.AdminDeduct,
                ReferenceId = adminId.ToString(),
                Description = request.Reason ?? "Admin credit deduction",
            });

            await _db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _logger.LogInformation(
                "Admin {AdminId} deducted {Credits} credits from craftsman {CraftsmanId}. New balance: {Balance}",
                adminId, request.Credits, request.CraftsmanId, balance.Balance);

            // Notify the craftsman — in-app (real-time via SignalR) + email.
            await _notifications.NotifyAsync(
                userId: request.CraftsmanId,
                type: "credit.deduct",
                title: $"{request.Credits} coins were deducted from your account",
                body: request.Reason ?? "Admin credit deduction",
                link: "/dashboard?tab=credits",
                alsoEmail: true,
                ct: ct);

            return new CreditBalanceDto { Balance = balance.Balance, UpdatedAt = balance.UpdatedAt };
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("Credit balance was modified concurrently. Please retry.");
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private async Task<CreditBalance> GetOrCreateBalanceAsync(Guid craftsmanId, CancellationToken ct)
    {
        var balance = await _db.CreditBalances
            .FirstOrDefaultAsync(b => b.CraftsmanId == craftsmanId, ct);

        if (balance is null)
        {
            balance = new CreditBalance { CraftsmanId = craftsmanId, Balance = 0 };
            _db.CreditBalances.Add(balance);
            await _db.SaveChangesAsync(ct);
        }

        return balance;
    }

    private static JobRequestDto MapToFullDto(JobRequest j) => new()
    {
        Id = j.Id,
        CustomerId = j.CustomerId,
        CustomerName = j.Customer?.FullName ?? "",
        TradeType = j.TradeType,
        Description = j.Description,
        SubCategory = j.SubCategory,
        Budget = j.Budget,
        Status = j.Status,
        CreatedAt = j.CreatedAt,
        PreferredDate = j.PreferredDate,
        Address = j.Address,
        Urgency = j.Urgency,
        ContactPhone = j.ContactPhone,
        ImageUrls = j.ImageUrls,
        Latitude = j.Latitude,
        Longitude = j.Longitude,
        BidCount = j.Bids.Count,
        Bids = j.Bids.Select(b => new BidDto
        {
            Id = b.Id,
            CraftsmanId = b.CraftsmanId,
            CraftsmanName = b.Craftsman?.FullName ?? "",
            CraftsmanPhone = b.Craftsman?.PhoneNumber ?? "",
            CraftsmanWhatsApp = b.Craftsman?.WhatsAppLink ?? "",
            Price = b.Price,
            Message = b.Message,
            ProposedDate = b.ProposedDate,
            Status = b.Status,
            CreatedAt = b.CreatedAt,
        }).ToList(),
        IsUnlocked = true,
        CreditsToUnlock = 0,
    };
}
