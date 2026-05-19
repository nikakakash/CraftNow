using System.Security.Cryptography;
using CraftNow.API.Data;
using CraftNow.API.Models;
using CraftNow.API.Models.DTOs.Credits;
using CraftNow.API.Models.DTOs.Referrals;
using CraftNow.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class ReferralService : IReferralService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ICreditService _creditService;
    private readonly ILogger<ReferralService> _logger;

    private const decimal DefaultReward = 10m;
    private const int CodeLength = 8;

    public ReferralService(ApplicationDbContext db, ILogger<ReferralService> logger, INotificationService notifications, ICreditService creditService)
    {
        _db = db;
        _logger = logger;
        _notifications = notifications;
        _creditService = creditService;
    }

    public async Task<ReferralCodeDto> GetOrCreateForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var existing = await _db.Referrals
            .Where(r => r.OwnerId == userId && r.RedeemedById == null && r.Status == ReferralStatus.Active)
            .FirstOrDefaultAsync(ct);
        if (existing is not null) return ToDto(existing);

        var code = await GenerateUniqueCodeAsync(ct);
        var row = new Referral
        {
            OwnerId = userId,
            Code = code,
            RewardAmount = DefaultReward,
            Currency = AppConstants.DefaultCurrency,
            Status = ReferralStatus.Active,
        };
        _db.Referrals.Add(row);
        await _db.SaveChangesAsync(ct);
        return ToDto(row);
    }

    public async Task<Referral?> RedeemAsync(Guid redeemerId, string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant();

        var row = await _db.Referrals
            .FirstOrDefaultAsync(r => r.Code == normalized && r.Status == ReferralStatus.Active, ct);
        if (row is null) return null;

        if (row.OwnerId == redeemerId) return null;
        if (row.RedeemedById is not null) return row;
        if (row.ExpiresAt.HasValue && row.ExpiresAt < DateTime.UtcNow)
        {
            row.Status = ReferralStatus.Expired;
            await _db.SaveChangesAsync(ct);
            return null;
        }

        var alreadyRedeemed = await _db.Referrals
            .AnyAsync(r => r.RedeemedById == redeemerId, ct);
        if (alreadyRedeemed) return null;

        row.RedeemedById = redeemerId;
        row.RedeemedAt = DateTime.UtcNow;
        row.Status = ReferralStatus.Redeemed;
        await _db.SaveChangesAsync(ct);

        // Actually grant the reward credits to the referral owner.
        if (row.RewardAmount > 0)
        {
            await _creditService.AdminGrantCreditsAsync(Guid.Empty,
                new AdminGrantCreditsRequest
                {
                    CraftsmanId = row.OwnerId,
                    Credits = (int)row.RewardAmount,
                    Reason = $"Referral reward: {row.Code}",
                }, ct);
        }

        _logger.LogInformation("Referral {Code} redeemed by {RedeemerId}. Owner {OwnerId} rewarded {Amount} {Currency}.",
            normalized, redeemerId, row.OwnerId, row.RewardAmount, row.Currency);

        await _notifications.NotifyAsync(
            userId: row.OwnerId,
            type: "referral.redeemed",
            title: "Your referral was redeemed",
            body: $"You earned {row.RewardAmount} {row.Currency} credit.",
            metadata: new { code = row.Code, amount = row.RewardAmount, currency = row.Currency });

        return row;
    }

    public async Task<List<ReferralCodeDto>> GetRedemptionsForOwnerAsync(Guid ownerId, CancellationToken ct = default)
    {
        var rows = await _db.Referrals
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId && r.Status == ReferralStatus.Redeemed)
            .OrderByDescending(r => r.RedeemedAt)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    private async Task<string> GenerateUniqueCodeAsync(CancellationToken ct)
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var buf = new char[CodeLength];
            var bytes = RandomNumberGenerator.GetBytes(CodeLength);
            for (var i = 0; i < CodeLength; i++) buf[i] = alphabet[bytes[i] % alphabet.Length];
            var candidate = new string(buf);
            var taken = await _db.Referrals.AnyAsync(r => r.Code == candidate, ct);
            if (!taken) return candidate;
        }
        throw new InvalidOperationException("Could not generate a unique referral code after multiple attempts.");
    }

    private static ReferralCodeDto ToDto(Referral r) => new()
    {
        Code = r.Code,
        RewardAmount = r.RewardAmount,
        Currency = r.Currency,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        RedeemedAt = r.RedeemedAt,
    };
}
