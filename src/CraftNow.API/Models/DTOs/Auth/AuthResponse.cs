using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Auth;

public class AuthResponse
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    /// <summary>Short-lived JWT. Send as Authorization: Bearer.</summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>Long-lived opaque token. Used once to mint a new access token via /auth/refresh.</summary>
    public string? RefreshToken { get; set; }

    /// <summary>Access-token lifetime in seconds (hint for clients).</summary>
    public int ExpiresInSeconds { get; set; }

    /// <summary>
    /// Back-compat alias for <see cref="AccessToken"/>. Older clients read `token`.
    /// </summary>
    public string Token
    {
        get => AccessToken;
        set => AccessToken = value;
    }
}
