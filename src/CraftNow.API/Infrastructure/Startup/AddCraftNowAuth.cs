using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Identity + JWT bearer + forwarded-headers. The SignalR query-string handler
/// lives here because browser WebSocket / EventSource clients can't set an
/// Authorization header directly — they pass <c>?access_token=...</c> on the hub URL.
/// </summary>
public static class CraftNowAuthExtensions
{
    public static IServiceCollection AddCraftNowAuth(this IServiceCollection services, IConfiguration config)
    {
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequiredLength = 6;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            // H1: emails are the primary channel for password reset and
            // transactional notifications. Identity enforces this at the DB
            // level (via NormalizedEmail unique index once the migration lands)
            // AND at the CreateAsync path. Profile updates have an additional
            // explicit check in AuthService.UpdateProfileAsync.
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        var jwtKey = config["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "Jwt:Key is not configured. Set via user-secrets (dev) or Jwt__Key env var (prod).");
        if (jwtKey.Length < 64)
            throw new InvalidOperationException(
                "Jwt:Key must be at least 64 characters for adequate HMAC-SHA256 security.");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = config["Jwt:Issuer"],
                ValidAudience = config["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                },

                // M15: after the JWT signature + lifetime pass, compare its
                // `ssv` claim (captured at issue time) against the user's
                // current SecurityStamp. A password change/reset bumps the
                // stamp via Identity, so any outstanding access token minted
                // before the change loses parity here and gets rejected.
                // Shrinks the post-reset exposure window from ~AccessTokenMinutes
                // to ~0.
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal;
                    if (principal is null) return;

                    var userIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                    var tokenStamp = principal.FindFirstValue("ssv");
                    if (string.IsNullOrEmpty(userIdStr) || string.IsNullOrEmpty(tokenStamp))
                    {
                        // Pre-M15 tokens don't carry ssv — refuse so the client
                        // is nudged into a refresh (which will mint a fresh one).
                        context.Fail("Token missing security-stamp claim; please re-authenticate.");
                        return;
                    }
                    if (!Guid.TryParse(userIdStr, out var userId))
                    {
                        context.Fail("Malformed user id in token.");
                        return;
                    }

                    var userManager = context.HttpContext.RequestServices
                        .GetRequiredService<UserManager<ApplicationUser>>();
                    var user = await userManager.FindByIdAsync(userId.ToString());
                    if (user is null || user.IsBanned || user.IsDeleted)
                    {
                        context.Fail("User no longer valid.");
                        return;
                    }
                    if (!string.Equals(user.SecurityStamp, tokenStamp, StringComparison.Ordinal))
                    {
                        context.Fail("Security stamp changed; please re-authenticate.");
                        return;
                    }
                }
            };
        });

        // Trust X-Forwarded-* from the reverse proxy in front of us (Azure App Service, nginx, etc.).
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
        });

        return services;
    }
}
