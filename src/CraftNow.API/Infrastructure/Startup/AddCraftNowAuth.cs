using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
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
            options.Password.RequiredLength = 8;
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
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

                // Default is 5 MINUTES, which silently stretched our 15-minute access
                // token to ~20. 30s is enough slack for ordinary server clock drift
                // (both ends are NTP-synced) without meaningfully extending the window
                // an expired token stays usable.
                ClockSkew = TimeSpan.FromSeconds(30)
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

                // M15: compare the JWT's `ssv` claim against the user's current
                // SecurityStamp. Cached for 30s to avoid a DB hit on every request.
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal;
                    if (principal is null) return;

                    var userIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                    var tokenStamp = principal.FindFirstValue("ssv");
                    if (string.IsNullOrEmpty(userIdStr) || string.IsNullOrEmpty(tokenStamp))
                    {
                        context.Fail("Token missing security-stamp claim; please re-authenticate.");
                        return;
                    }
                    if (!Guid.TryParse(userIdStr, out var userId))
                    {
                        context.Fail("Malformed user id in token.");
                        return;
                    }

                    var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                    var cacheKey = $"user:stamp:{userId}";

                    if (!cache.TryGetValue<(string Stamp, bool Valid)>(cacheKey, out var cached))
                    {
                        var userManager = context.HttpContext.RequestServices
                            .GetRequiredService<UserManager<ApplicationUser>>();
                        var user = await userManager.FindByIdAsync(userId.ToString());

                        cached = (user?.SecurityStamp ?? "", user is not null && !user.IsBanned && !user.IsDeleted);
                        cache.Set(cacheKey, cached, TimeSpan.FromSeconds(30));
                    }

                    if (!cached.Valid)
                    {
                        context.Fail("User no longer valid.");
                        return;
                    }
                    if (!string.Equals(cached.Stamp, tokenStamp, StringComparison.Ordinal))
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
