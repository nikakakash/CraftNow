using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        ApplicationDbContext db,
        IConfiguration config,
        ILogger<RefreshTokenService> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    /// <summary>Sliding (idle) lifetime — pushed forward on every rotation.</summary>
    private int LifetimeDays =>
        int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) && d > 0 ? d : 30;

    /// <summary>Hard cap on total chain age. Never extended by rotation.</summary>
    private int AbsoluteLifetimeDays =>
        int.TryParse(_config["Jwt:RefreshTokenAbsoluteDays"], out var d) && d > 0 ? d : 90;

    /// <summary>
    /// Rotation overlap window. A client that sends a request, has the response dropped
    /// (flaky mobile data, laptop lid closed), and retries with its original token is not
    /// an attacker — it just never learned about the successor. Within this window we
    /// issue a fresh token instead of tripping breach detection. Auth0 ships the same
    /// mechanism as "Rotation Overlap Period" for exactly this reason.
    /// </summary>
    private int GraceSeconds =>
        int.TryParse(_config["Jwt:RefreshTokenGraceSeconds"], out var s) && s >= 0 ? s : 60;

    public async Task<IssuedRefreshToken> IssueAsync(Guid userId, string? ip, string? userAgent, CancellationToken ct = default)
    {
        // Fresh login — this is the only place the absolute clock starts.
        var absoluteExpiresAt = DateTime.UtcNow.AddDays(AbsoluteLifetimeDays);
        return await PersistAsync(userId, absoluteExpiresAt, ip, userAgent, ct);
    }

    /// <summary>
    /// Mints and stores one token. <paramref name="absoluteExpiresAt"/> is passed in rather
    /// than computed so rotation can inherit the chain's original deadline.
    /// </summary>
    private async Task<IssuedRefreshToken> PersistAsync(
        Guid userId,
        DateTime absoluteExpiresAt,
        string? ip,
        string? userAgent,
        CancellationToken ct)
    {
        var raw = GenerateRawToken();
        var slidingExpiresAt = DateTime.UtcNow.AddDays(LifetimeDays);

        // The chain dies at whichever comes first. Reporting the earlier of the two keeps
        // the client's stored expiry honest as the absolute deadline approaches.
        var effectiveExpiry = slidingExpiresAt < absoluteExpiresAt ? slidingExpiresAt : absoluteExpiresAt;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(raw),
            ExpiresAt = slidingExpiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt,
            CreatedByIp = ip,
            UserAgent = Truncate(userAgent, 256)
        });

        await _db.SaveChangesAsync(ct);
        return new IssuedRefreshToken(raw, effectiveExpiry);
    }

    public async Task<(ApplicationUser User, IssuedRefreshToken NewToken)?> RotateAsync(string rawToken, string? ip, string? userAgent, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;

        var hash = Hash(rawToken);
        var existing = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null || existing.User is null) return null;
        // Banned or soft-deleted users cannot rotate.
        if (existing.User.IsBanned || existing.User.IsDeleted) return null;

        if (!existing.IsActive)
            return await HandleInactiveTokenAsync(existing, ip, userAgent, ct);

        var newRaw = GenerateRawToken();
        var newHash = Hash(newRaw);
        var newSliding = DateTime.UtcNow.AddDays(LifetimeDays);
        // Inherit, never extend — this is what makes the absolute cap bite.
        var absolute = existing.AbsoluteExpiresAt;
        var effectiveExpiry = newSliding < absolute ? newSliding : absolute;

        existing.RevokedAt = DateTime.UtcNow;
        existing.ReplacedByTokenHash = newHash;

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            ExpiresAt = newSliding,
            AbsoluteExpiresAt = absolute,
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

        return (existing.User, new IssuedRefreshToken(newRaw, effectiveExpiry));
    }

    /// <summary>
    /// A token that exists but is no longer usable. Which of the four reasons it is
    /// determines whether this is an attack or a normal event, and they must not be
    /// collapsed into a bare <c>null</c> — that is what made token theft invisible.
    ///
    /// Ordering matters: expiry is checked before reuse, because an expired-but-rotated
    /// token would otherwise look like reuse and needlessly nuke every session.
    /// </summary>
    private async Task<(ApplicationUser User, IssuedRefreshToken NewToken)?> HandleInactiveTokenAsync(
        RefreshToken existing,
        string? ip,
        string? userAgent,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // 1. Chain hit its hard ceiling. Expected, not suspicious.
        if (now >= existing.AbsoluteExpiresAt)
        {
            _logger.LogInformation(
                "Refresh rejected: absolute session lifetime reached for user {UserId}.",
                existing.UserId);
            return null;
        }

        // 2. Idled out.
        if (now >= existing.ExpiresAt)
        {
            _logger.LogInformation(
                "Refresh rejected: token expired (idle) for user {UserId}.",
                existing.UserId);
            return null;
        }

        // 3. Revoked, but never rotated — i.e. an explicit logout, a password change, or a
        //    ban. The user's own action. Reject the request and leave other sessions alone.
        if (!existing.WasRotated)
            return null;

        // 4. Revoked BY rotation, and presented again. Either a retry that lost its
        //    response, or a stolen token being replayed.
        var sinceRevoked = now - existing.RevokedAt!.Value;

        if (sinceRevoked <= TimeSpan.FromSeconds(GraceSeconds))
        {
            // Inside the overlap window. Hand out a fresh token on the same chain and do
            // NOT touch the old row — writing ReplacedByTokenHash a second time would
            // fight the [ConcurrencyCheck] and destroy the original chain pointer.
            _logger.LogInformation(
                "Refresh replay within {GraceSeconds}s grace window for user {UserId}; issuing new token.",
                GraceSeconds, existing.UserId);

            var issued = await PersistAsync(
                existing.UserId, existing.AbsoluteExpiresAt, ip, userAgent, ct);
            return (existing.User!, issued);
        }

        // Past the window: treat as theft. Per RFC 9700 the whole family dies, which logs
        // out both the attacker and the legitimate user — the latter re-authenticates and
        // the stolen token is worthless.
        _logger.LogWarning(
            "Refresh token reuse detected for user {UserId} — revoking all sessions. " +
            "Token was rotated {SecondsAgo:F0}s ago. Presenting IP {Ip}, UA {UserAgent}.",
            existing.UserId, sinceRevoked.TotalSeconds, ip ?? "unknown", userAgent ?? "unknown");

        await RevokeAllForUserAsync(existing.UserId, ct);
        return null;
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
