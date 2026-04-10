using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Services;

// #region agent log
using System.Text.Json;
// #endregion

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var response = await _authService.RegisterAsync(request);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            // #region agent log
            AuthControllerAgentLog.Write("AuthController.cs:Register:unhandled", "unexpected exception", "H4", new { type = ex.GetType().Name, message = ex.Message });
            // #endregion
            throw;
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        try
        {
            var response = await _authService.LoginAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { error = "Invalid credentials." });
        }
        catch (Exception ex)
        {
            // #region agent log
            AuthControllerAgentLog.Write("AuthController.cs:Login:unhandled", "unexpected exception", "H4", new { type = ex.GetType().Name, message = ex.Message });
            // #endregion
            throw;
        }
    }

    [Authorize]
    [HttpPatch("profile")]
    public async Task<ActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _authService.UpdateProfileAsync(userId, request);
            return Ok(new { message = "Profile updated successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        try
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _authService.ChangePasswordAsync(userId, request);
            return Ok(new { message = "Password changed successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}

// #region agent log
internal static class AuthControllerAgentLog
{
    public static void Write(string location, string message, string hypothesisId, object? data)
    {
        try
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CraftNow.sln")))
                dir = dir.Parent;
            var root = dir?.FullName ?? AppContext.BaseDirectory;
            var line = JsonSerializer.Serialize(new { sessionId = "458be9", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), location, message, hypothesisId, data });
            File.AppendAllText(Path.Combine(root, "debug-458be9.log"), line + "\n");
        }
        catch { }
    }
}
// #endregion
