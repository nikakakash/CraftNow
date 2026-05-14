using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public record IssuedRefreshToken(string RawToken, DateTime ExpiresAt);

public interface IRefreshTokenService
{
    /// <summary>Mint a new refresh token, persist its hash, and return the raw (one-time) token to the caller.</summary>
    Task<IssuedRefreshToken> IssueAsync(Guid userId, string? ip, string? userAgent, CancellationToken ct = default);

    /// <summary>
    /// Validate the raw token, rotate it (revoke old + issue new), and return the new one along with the owning user.
    /// Returns null if the token is unknown, expired, or already revoked.
    /// </summary>
    Task<(ApplicationUser User, IssuedRefreshToken NewToken)?> RotateAsync(string rawToken, string? ip, string? userAgent, CancellationToken ct = default);

    /// <summary>Revoke a specific refresh token (e.g., on logout).</summary>
    Task RevokeAsync(string rawToken, CancellationToken ct = default);

    /// <summary>Revoke every active refresh token belonging to the user (ban, password reset, stolen device).</summary>
    Task RevokeAllForUserAsync(Guid userId, CancellationToken ct = default);
}
