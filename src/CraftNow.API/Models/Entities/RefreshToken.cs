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
    public DateTime ExpiresAt { get; set; }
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

    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}
