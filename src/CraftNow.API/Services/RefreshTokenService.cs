using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public RefreshTokenService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private int LifetimeDays =>
        int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) && d > 0 ? d : 30;

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var raw = GenerateRawToken();
        var hash = Hash(raw);
        var expiresAt = DateTime.UtcNow.AddDays(LifetimeDays);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            ExpiresAt = expiresAt,
            CreatedByIp = ip,
            UserAgent = Truncate(userAgent, 256)
        });

        await _db.SaveChangesAsync(ct);
        return new IssuedRefreshToken(raw, expiresAt);
    }

    public async Task<(ApplicationUser User, IssuedRefreshToken NewToken)?> RotateAsync(string rawToken, string? ip, string? userAgent, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;

        var hash = Hash(rawToken);
        var existing = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null || existing.User is null) return null;
        if (!existing.IsActive) return null;
        // Banned or soft-deleted users cannot rotate.
        if (existing.User.IsBanned || existing.User.IsDeleted) return null;

        var newRaw = GenerateRawToken();
        var newHash = Hash(newRaw);
        var newExpires = DateTime.UtcNow.AddDays(LifetimeDays);

        existing.RevokedAt = DateTime.UtcNow;
        existing.ReplacedByTokenHash = newHash;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            ExpiresAt = newExpires,
            CreatedByIp = ip,
            UserAgent = Truncate(userAgent, 256)
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // M5: another rotation won the race. The [ConcurrencyCheck] on
            // ReplacedByTokenHash meant EF emitted `WHERE ReplacedByTokenHash
            // IS NULL` on the UPDATE; the other request has already set it,
            // so we get 0 affected rows. Reject the rotation — same outward
            // behaviour as any other invalid-token case. The legit client
            // will retry with the token it already received; an attacker
            // presenting a stolen-but-already-rotated token gets null and
            // falls off the session.
            return null;
        }

        return (existing.User, new IssuedRefreshToken(newRaw, newExpires));
    }

    public async Task RevokeAsync(string rawToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return;

        var hash = Hash(rawToken);
        var existing = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (existing is null || existing.RevokedAt is not null) return;

        existing.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        if (_db.Database.IsRelational())
        {
            await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow), ct);
        }
        else
        {
            // InMemory fallback — load-and-mutate.
            var now = DateTime.UtcNow;
            var active = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var t in active)
                t.RevokedAt = now;
            if (active.Count > 0) await _db.SaveChangesAsync(ct);
        }
    }

    private static string GenerateRawToken()
    {
        // 48 bytes → 64-char URL-safe base64.
        var bytes = new byte[48];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string Hash(string raw)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(raw);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static string? Truncate(string? s, int max)
        => string.IsNullOrEmpty(s) ? s : (s.Length <= max ? s : s[..max]);
}
