using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;

    public AuthService(UserManager<ApplicationUser> userManager, IConfiguration config)
    {
        _userManager = userManager;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        // #region agent log
        AgentDebugLog.Write("AuthService.cs:RegisterAsync:entry", "register entered", "H2", new { role = request.Role.ToString(), phoneLen = request.PhoneNumber?.Length ?? 0, hasEmail = !string.IsNullOrEmpty(request.Email) });
        // #endregion
        var user = new ApplicationUser
        {
            UserName = request.PhoneNumber,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = request.Role,
            Trades = request.Role == UserRole.Craftsman ? request.Trades ?? [] : [],
            Bio = request.Bio
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Registration failed: {errors}");
        }

        // #region agent log
        AgentDebugLog.Write("AuthService.cs:RegisterAsync:afterCreate", "CreateAsync succeeded", "H2", new { userId = user.Id.ToString() });
        // #endregion
        var roleResult = await _userManager.AddToRoleAsync(user, request.Role.ToString());
        // #region agent log
        AgentDebugLog.Write("AuthService.cs:RegisterAsync:afterAddRole", "AddToRoleAsync completed", "H2", new { succeeded = roleResult.Succeeded, errors = roleResult.Errors.Select(e => e.Description).ToArray() });
        // #endregion

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Role = user.Role,
            Token = await GenerateJwtTokenAsync(user)
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        // #region agent log
        AgentDebugLog.Write("AuthService.cs:LoginAsync:entry", "login entered", "H3", new { identifierLen = request.PhoneOrEmail?.Length ?? 0 });
        // #endregion
        var user = await _userManager.FindByNameAsync(request.PhoneOrEmail)
                   ?? await _userManager.FindByEmailAsync(request.PhoneOrEmail);
        // #region agent log
        AgentDebugLog.Write("AuthService.cs:LoginAsync:afterLookup", "user lookup", "H3", new { found = user != null, userId = user?.Id.ToString() });
        // #endregion

        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (user.IsBanned)
            throw new UnauthorizedAccessException("Your account has been suspended.");

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Role = user.Role,
            Token = await GenerateJwtTokenAsync(user)
        };
    }

    public async Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        if (request.FirstName is not null) user.FirstName = request.FirstName;
        if (request.LastName is not null) user.LastName = request.LastName;
        if (request.Bio is not null) user.Bio = request.Bio;
        if (request.City is not null) user.City = request.City;
        if (request.PhoneNumber is not null) user.PhoneNumber = request.PhoneNumber;
        if (request.ProfilePhotoUrl is not null) user.ProfilePhotoUrl = request.ProfilePhotoUrl;
        if (request.Trades is not null) user.Trades = request.Trades;
        if (request.AvailabilityNote is not null) user.AvailabilityNote = request.AvailabilityNote;
        if (request.PortfolioUrls is not null) user.PortfolioUrls = request.PortfolioUrls;
        if (request.VerificationDocumentUrl is not null)
        {
            user.VerificationDocumentUrl = request.VerificationDocumentUrl;
            user.VerificationStatus = VerificationStatus.Pending;
            user.VerificationDeniedReason = null;
        }
        if (request.AvailabilitySchedule is not null) user.AvailabilityScheduleJson = request.AvailabilitySchedule;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Profile update failed: {errors}");
        }
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password change failed: {errors}");
        }
    }

    private async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
    {
        // #region agent log
        var jwtKey = _config["Jwt:Key"];
        AgentDebugLog.Write("AuthService.cs:GenerateJwtToken", "jwt config presence", "H1", new { hasKey = !string.IsNullOrEmpty(jwtKey), keyLen = jwtKey?.Length ?? 0, hasIssuer = !string.IsNullOrEmpty(_config["Jwt:Issuer"]), hasAudience = !string.IsNullOrEmpty(_config["Jwt:Audience"]) });
        // #endregion
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey!));

        // Get all Identity roles for this user
        var identityRoles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("phone", user.PhoneNumber ?? "")
        };

        // Add Identity roles (e.g., "Admin") as additional role claims
        foreach (var role in identityRoles)
        {
            if (role != user.Role.ToString()) // avoid duplicate
                claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

// #region agent log
internal static class AgentDebugLog
{
    public static void Write(string location, string message, string hypothesisId, object? data)
    {
        try
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CraftNow.sln")))
                dir = dir.Parent;
            var root = dir?.FullName ?? AppContext.BaseDirectory;
            var line = JsonSerializer.Serialize(new
            {
                sessionId = "458be9",
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                location,
                message,
                hypothesisId,
                data
            });
            File.AppendAllText(Path.Combine(root, "debug-458be9.log"), line + "\n");
        }
        catch { /* ignore debug log failures */ }
    }
}
// #endregion
