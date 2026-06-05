using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Email;
using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly IEmailSender _email;
    private readonly IGeocoder _geocoder;
    private readonly ICreditService _credits;
    private readonly INotificationService _notifications;
    private readonly ILogger<AuthService> _logger;

    /// <summary>
    /// M3: per-email sliding-window rate limiter for password-reset requests.
    /// Keyed on normalized email, tracks the last <see cref="ResetMaxPerWindow"/>
    /// request timestamps; a new request within the window is silently dropped
    /// (consistent with the endpoint's "never confirm who's registered" stance).
    /// Static so it survives scoped-service-lifetime churn on a single API
    /// instance. On horizontal scaling, move this to Redis — see note below.
    /// </summary>
    private static readonly ConcurrentDictionary<string, Queue<DateTime>> _resetHits = new();
    private const int ResetMaxPerWindow = 3;
    private static readonly TimeSpan ResetWindow = TimeSpan.FromHours(1);

    public AuthService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IConfiguration config,
        IRefreshTokenService refreshTokens,
        IEmailSender email,
        IGeocoder geocoder,
        ICreditService credits,
        INotificationService notifications,
        ILogger<AuthService> logger)
    {
        _db = db;
        _userManager = userManager;
        _config = config;
        _refreshTokens = refreshTokens;
        _email = email;
        _logger = logger;
        _geocoder = geocoder;
        _credits = credits;
        _notifications = notifications;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ip = null, string? userAgent = null, CancellationToken ct = default)
    {
        if (request.Role == UserRole.Admin)
            throw new InvalidOperationException("Cannot self-register as Admin.");

        // Reject if a live user already holds this phone number. Identity's
        // RequireUniqueEmail guards emails; phone has no framework equivalent,
        // so we check explicitly here + enforce via a DB unique index.
        var phoneInUse = await _db.Users.AnyAsync(
            u => u.PhoneNumber == request.PhoneNumber && !u.IsDeleted, ct);
        if (phoneInUse)
            throw new InvalidOperationException("That phone number is already registered.");

        var isCraftsman = request.Role == UserRole.Craftsman;
        var user = new ApplicationUser
        {
            UserName = request.PhoneNumber,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = request.Role,
            Trades = isCraftsman ? request.Trades ?? [] : [],
            Bio = request.Bio,
            // Craftsman profile essentials captured at signup; richer fields are
            // completed later in Settings. Customers ignore these.
            City = string.IsNullOrWhiteSpace(request.City) ? "თბილისი" : request.City!,
            ProfilePhotoUrl = isCraftsman ? request.ProfilePhotoUrl : null,
            ExperienceYears = isCraftsman ? request.ExperienceYears : null,
            Skills = isCraftsman ? (request.Skills ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Take(20).ToList() : [],
            PortfolioUrls = isCraftsman ? (request.PortfolioUrls ?? []).Take(20).ToList() : [],
            // New craftsmen start in Pending verification — invisible to customers
            // until an admin approves them via /admin/verifications. Signup credits
            // are granted on approval, not here, so the craftsman has incentive to
            // complete their profile while waiting.
            VerificationStatus = isCraftsman ? VerificationStatus.Pending : VerificationStatus.None,
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Registration failed: {errors}");
        }

        await _userManager.AddToRoleAsync(user, request.Role.ToString());

        // Notify new craftsmen that their profile is under review. Credits are
        // granted later when an admin approves the verification — not at signup.
        if (isCraftsman)
        {
            try
            {
                await _notifications.NotifyAsync(
                    userId: user.Id,
                    type: "verification.pending",
                    title: "Your profile is under review",
                    body: "We'll notify you once an admin has reviewed and approved your profile.",
                    link: "/dashboard",
                    ct: ct);
            }
            catch (Exception ex) { _logger.LogError(ex, "Pending-verification notification failed for {UserId}", user.Id); }
        }

        return await BuildAuthResponseAsync(user, ip, userAgent, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ip = null, string? userAgent = null, CancellationToken ct = default)
    {
        var user = await _userManager.FindByNameAsync(request.PhoneOrEmail)
                   ?? await _userManager.FindByEmailAsync(request.PhoneOrEmail);

        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (user.IsBanned)
            throw new UnauthorizedAccessException("Your account has been suspended.");

        return await BuildAuthResponseAsync(user, ip, userAgent, ct);
    }

    public async Task<AuthResponse?> RefreshAsync(string refreshToken, string? ip = null, string? userAgent = null, CancellationToken ct = default)
    {
        var result = await _refreshTokens.RotateAsync(refreshToken, ip, userAgent, ct);
        if (result is null) return null;

        var (user, newToken) = result.Value;
        var expiresMinutes = AccessTokenMinutes();
        var accessToken = GenerateJwtToken(user, await _userManager.GetRolesAsync(user), expiresMinutes);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Role = user.Role,
            AccessToken = accessToken,
            RefreshToken = newToken.RawToken,
            ExpiresInSeconds = expiresMinutes * 60
        };
    }

    public Task LogoutAsync(string refreshToken, CancellationToken ct = default)
        => _refreshTokens.RevokeAsync(refreshToken, ct);

    public async Task RequestPasswordResetAsync(string email, CancellationToken ct = default)
    {
        // Intentionally opaque: we do the work if the user exists, but never reveal
        // to the caller whether the address is registered (prevents user enumeration).
        if (string.IsNullOrWhiteSpace(email)) return;

        // M3: per-email rate limit. The controller-level `auth` policy covers
        // per-IP, but a multi-IP botnet can still spam a target's inbox with
        // reset-links-a-minute. This second gate caps it at 3/hour per email
        // regardless of source IP. Same opaque failure — silent drop.
        if (!TryAcquireResetSlot(email)) return;

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null) return;

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encoded = Uri.EscapeDataString(token);
        var frontendUrl = _config["Frontend:BaseUrl"]?.TrimEnd('/') ?? "http://localhost:3000";
        var link = $"{frontendUrl}/auth/reset-password?email={Uri.EscapeDataString(email)}&token={encoded}";

        var html = $@"
<p>Hi {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
<p>Someone (hopefully you) requested a password reset for your CraftNow account.</p>
<p><a href=""{link}"">Reset your password</a></p>
<p>If you didn't request this, ignore this email. The link expires in a short while.</p>
<p>— CraftNow</p>";
        var text = $"Reset your CraftNow password: {link}";

        try
        {
            await _email.SendAsync(new EmailMessage
            {
                ToAddress = email,
                ToName = user.FullName,
                Subject = "Reset your CraftNow password",
                HtmlBody = html,
                TextBody = text,
                Template = "password-reset"
            }, ct);
        }
        catch (Exception ex)
        {
            // Never surface email transport errors to the caller in the reset
            // flow, but DO log — a misconfigured SMTP host or revoked API key
            // would otherwise stay invisible indefinitely.
            _logger.LogError(ex, "Failed to send password-reset email to {Email}", email);
        }
    }

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            return false;

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null) return false;

        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded) return false;

        // Security: invalidate every outstanding refresh token so stolen sessions are cut.
        await _refreshTokens.RevokeAllForUserAsync(user.Id, ct);

        return true;
    }

    public async Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        if (request.FirstName is not null) user.FirstName = request.FirstName;
        if (request.LastName is not null) user.LastName = request.LastName;
        if (request.Bio is not null) user.Bio = request.Bio;
        if (request.City is not null) user.City = request.City;
        if (request.PhoneNumber is not null)
        {
            var phoneTaken = await _db.Users.AnyAsync(
                u => u.PhoneNumber == request.PhoneNumber && u.Id != user.Id && !u.IsDeleted, ct);
            if (phoneTaken)
                throw new InvalidOperationException("That phone number is already in use.");

            user.PhoneNumber = request.PhoneNumber;
            // UserName was set to PhoneNumber at registration — keep them in sync
            // so login-by-phone (FindByNameAsync) keeps working after a phone change.
            user.UserName = request.PhoneNumber;
            user.NormalizedUserName = _userManager.NormalizeName(request.PhoneNumber);
        }
        if (request.Email is not null)
        {
            // H1: reject if another live user already holds this email. Without
            // this guard a user could squat e.g. admin@craftnow.ge and then
            // hijack the password-reset flow for that address. Identity's
            // RequireUniqueEmail protects the registration path, but profile
            // updates still need this explicit check.
            var existing = await _userManager.FindByEmailAsync(request.Email);
            if (existing is not null && existing.Id != user.Id)
                throw new InvalidOperationException("That email is already in use.");

            user.Email = request.Email;
            user.NormalizedEmail = _userManager.NormalizeEmail(request.Email);
        }
        if (request.HourlyRate is not null) user.HourlyRate = request.HourlyRate;
        if (request.IsAvailable is not null) user.IsAvailable = request.IsAvailable.Value;
        if (request.ProfilePhotoUrl is not null) user.ProfilePhotoUrl = request.ProfilePhotoUrl;
        if (request.Trades is not null) user.Trades = request.Trades;
        if (request.ExperienceYears is not null) user.ExperienceYears = request.ExperienceYears;
        if (request.Skills is not null)
            user.Skills = request.Skills.Where(s => !string.IsNullOrWhiteSpace(s)).Take(20).ToList();
        if (request.AvailabilityNote is not null) user.AvailabilityNote = request.AvailabilityNote;
        if (request.PortfolioUrls is not null) user.PortfolioUrls = request.PortfolioUrls;
        if (request.VerificationDocumentUrl is not null)
        {
            user.VerificationDocumentUrl = request.VerificationDocumentUrl;
            user.VerificationStatus = VerificationStatus.Pending;
            user.VerificationDeniedReason = null;
        }
        if (request.AvailabilitySchedule is not null) user.AvailabilityScheduleJson = request.AvailabilitySchedule;

        // Service location: null = leave alone, "" = clear, anything else = geocode.
        // A geocode failure quietly clears the coord rather than erroring the whole
        // profile save — the craftsman will just see "no service location set" in the UI.
        if (request.ServiceLocationQuery is not null)
        {
            var query = request.ServiceLocationQuery.Trim();
            if (query.Length == 0)
            {
                user.ServiceLatitude = null;
                user.ServiceLongitude = null;
            }
            else
            {
                var coords = await _geocoder.GeocodeAsync(query, ct);
                user.ServiceLatitude = coords?.Latitude;
                user.ServiceLongitude = coords?.Longitude;
            }
        }

        // Map presence mode transitions. Parsing is explicit so an unknown value
        // (maybe from a stale/rogue client) produces a clean 400 instead of silently
        // writing garbage. Switching TO Static requires a service coord — otherwise
        // the craftsman would opt in with nothing to pin. Switching AWAY from Live
        // defensively clears OnlineUntil so the next stale heartbeat is rejected.
        if (request.MapPresenceMode is not null)
        {
            if (!Enum.TryParse<MapPresenceMode>(request.MapPresenceMode, ignoreCase: true, out var nextMode))
                throw new InvalidOperationException("Invalid MapPresenceMode — must be Off, Static, or Live.");

            if (nextMode == MapPresenceMode.Static
                && (user.ServiceLatitude is null || user.ServiceLongitude is null))
            {
                throw new InvalidOperationException("Set your workshop location before enabling static map visibility.");
            }

            if (user.MapPresenceMode == MapPresenceMode.Live && nextMode != MapPresenceMode.Live)
            {
                user.OnlineUntil = null;
            }

            user.MapPresenceMode = nextMode;
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Profile update failed: {errors}");
        }
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password change failed: {errors}");
        }

        // Security best practice: invalidate every outstanding session on password change.
        user.MustChangePassword = false;
        await _userManager.UpdateAsync(user);
        await _refreshTokens.RevokeAllForUserAsync(user.Id, ct);
    }

    public async Task DeleteAccountAsync(Guid userId, string password, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        // Require password confirmation to prevent CSRF / stolen-session abuse.
        if (!await _userManager.CheckPasswordAsync(user, password))
            throw new InvalidOperationException("Incorrect password.");

        // Admins cannot self-delete — force another admin to remove them
        // to prevent accidental platform lockout.
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains("Admin"))
            throw new InvalidOperationException("Admin accounts cannot be self-deleted. Contact another administrator.");

        // Soft-delete: flip the flag and scrub PII. EF global query filters
        // hide this user from all normal reads (craftsmen list, reviews, etc.).
        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;

        // Anonymize PII so the row is GDPR-safe. Keep the Id for referential
        // integrity (bookings, reviews, bids still reference it).
        user.FirstName = "Deleted";
        user.LastName = "User";
        user.Email = $"deleted-{userId}@craftnow.invalid";
        user.NormalizedEmail = _userManager.NormalizeEmail(user.Email);
        user.PhoneNumber = null;
        user.UserName = $"deleted-{userId}";
        user.NormalizedUserName = user.UserName.ToUpperInvariant();
        user.Bio = null;
        user.ProfilePhotoUrl = null;
        user.PortfolioUrls = [];
        user.Skills = [];
        user.ExperienceYears = null;
        user.VerificationDocumentUrl = null;
        user.City = null;

        await _userManager.UpdateAsync(user);

        // Kill every session — access tokens die on next request (ssv mismatch
        // after the SecurityStamp bump from UpdateAsync), refresh tokens are
        // explicitly revoked.
        await _refreshTokens.RevokeAllForUserAsync(user.Id, ct);
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(ApplicationUser user, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var expiresMinutes = AccessTokenMinutes();
        var accessToken = GenerateJwtToken(user, roles, expiresMinutes);

        var issued = await _refreshTokens.IssueAsync(user.Id, ip, userAgent, ct);

        return new AuthResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Role = user.Role,
            AccessToken = accessToken,
            RefreshToken = issued.RawToken,
            ExpiresInSeconds = expiresMinutes * 60
        };
    }

    private int AccessTokenMinutes()
        => int.TryParse(_config["Jwt:AccessTokenMinutes"], out var m) && m > 0 ? m : 15;

    /// <summary>
    /// M3: returns true if this email can request another reset right now,
    /// false if it has already used its <see cref="ResetMaxPerWindow"/> slots
    /// in the last <see cref="ResetWindow"/>. Dequeues stale timestamps on
    /// every call so memory is bounded. Single-instance only; revisit for
    /// horizontal scaling (Redis sorted set keyed on email).
    /// </summary>
    private bool TryAcquireResetSlot(string email)
    {
        var key = _userManager.NormalizeEmail(email) ?? email.ToLowerInvariant();
        var now = DateTime.UtcNow;
        var cutoff = now - ResetWindow;

        var queue = _resetHits.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (queue)
        {
            // Drop expired stamps first — keeps the queue tight and lets the
            // dict entry be garbage-collected for emails that go quiet.
            while (queue.Count > 0 && queue.Peek() < cutoff) queue.Dequeue();
            // M3: remove the dict entry entirely when the queue drains so
            // emails that go quiet don't leak memory indefinitely.
            if (queue.Count == 0)
                _resetHits.TryRemove(key, out _);
            if (queue.Count >= ResetMaxPerWindow) return false;
            queue.Enqueue(now);
            return true;
        }
    }

    private string GenerateJwtToken(ApplicationUser user, IList<string> identityRoles, int expiresMinutes)
    {
        var jwtKey = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("phone", user.PhoneNumber ?? ""),
            // Email is empty string for legacy users who signed up before email
            // became required. The frontend uses this to decide whether to gate
            // the app behind an email-capture modal on next login.
            new(ClaimTypes.Email, user.Email ?? ""),
            // M15: Identity's SecurityStamp rotates automatically on password
            // change / reset. Including it here and validating on every request
            // lets the auth pipeline reject access tokens issued before the
            // latest password change — shrinking the post-reset exposure
            // window from up to 60 min to "until the next request."
            new("ssv", user.SecurityStamp ?? ""),
            new("isVerified", user.IsVerified ? "true" : "false"),
            new("verificationStatus", user.VerificationStatus.ToString()),
            new("trades", string.Join(",", user.Trades.Select(t => (int)t)))
        };

        foreach (var role in identityRoles)
        {
            if (role != user.Role.ToString())
                claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
