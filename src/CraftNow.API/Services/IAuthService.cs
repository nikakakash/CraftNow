using CraftNow.API.Models.DTOs.Auth;

namespace CraftNow.API.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ip = null, string? userAgent = null);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ip = null, string? userAgent = null);
    Task<AuthResponse?> RefreshAsync(string refreshToken, string? ip = null, string? userAgent = null);
    Task LogoutAsync(string refreshToken);
    Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task RequestPasswordResetAsync(string email);
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword);
    Task DeleteAccountAsync(Guid userId, string password);
}
