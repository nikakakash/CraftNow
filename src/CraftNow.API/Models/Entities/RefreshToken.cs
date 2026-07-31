using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.Entities;

/// <summary>
/// Long-lived token used to mint new access tokens without re-authenticating.
/// Only the SHA-256 hash is stored; the raw token lives client-side only.
/// Tokens are single-use: when redeemed, they are revoked and a new one is issued (rotation).
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    /// <summary>SHA-256 hex (64 chars) of the raw token.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Sliding (idle) expiry. Each rotation pushes this forward, so a user who keeps
    /// using the app never trips it. Matches Auth0's 30-day idle-lifetime default.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Absolute expiry for the entire rotation chain. Set once at login and copied
    /// verbatim into every rotated successor — rotation must NEVER extend it. This is
    /// what caps total session age regardless of activity.
    ///
    /// Why it exists: NIST SP 800-63B says "a definite reauthentication overall timeout
    /// SHALL be established, which SHOULD be no more than 30 days at AAL1", and the OWASP
    /// Session Management Cheat Sheet requires an absolute timeout on all sessions. We run
    /// 90 days rather than 30 — a documented deviation (ASVS permits these when justified)
    /// because CraftNow users book a craftsman a couple of times a year and monthly forced
    /// re-login would be pure friction. Tunable via Jwt:RefreshTokenAbsoluteDays.
    /// </summary>
    public DateTime AbsoluteExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// When this token is rotated, points to the hash of the new token (audit trail).
    /// M5: also serves as the optimistic-concurrency token. RotateAsync sets this
    /// from null → newHash; EF Core adds <c>WHERE ReplacedByTokenHash IS NULL</c>
    /// to the UPDATE, so two racing rotations of the same token can't both succeed
    /// — the second throws <c>DbUpdateConcurrencyException</c> and is rejected.
    /// </summary>
    [ConcurrencyCheck]
    public string? ReplacedByTokenHash { get; set; }

    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }

    /// <summary>Was rotated into a successor (as opposed to revoked by logout or ban).</summary>
    public bool WasRotated => ReplacedByTokenHash is not null;

    public bool IsActive =>
        RevokedAt is null &&
        DateTime.UtcNow < ExpiresAt &&
        DateTime.UtcNow < AbsoluteExpiresAt;
}
