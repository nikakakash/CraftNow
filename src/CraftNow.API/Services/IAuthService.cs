using CraftNow.API.Models.DTOs.Auth;

namespace CraftNow.API.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ip = null, string? userAgent = null, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ip = null, string? userAgent = null, CancellationToken ct = default);
    Task<AuthResponse?> RefreshAsync(string refreshToken, string? ip = null, string? userAgent = null, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
    Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default);
    Task RequestPasswordResetAsync(string email, CancellationToken ct = default);
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default);
    Task DeleteAccountAsync(Guid userId, string password, CancellationToken ct = default);
}
