using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Three named rate-limit policies attached via <c>[EnableRateLimiting("name")]</c>:
/// <list type="bullet">
///   <item><c>auth</c> — 5 req/min per IP on anonymous auth endpoints.</item>
///   <item><c>upload</c> — 20 uploads/hour per authenticated user.</item>
///   <item><c>messaging</c> — 30 messages/minute per authenticated user.</item>
/// </list>
/// All return 429 on overflow; none queue (QueueLimit = 0).
/// </summary>
public static class CraftNowRateLimitsExtensions
{
    public static IServiceCollection AddCraftNowRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy("auth", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.AddPolicy("upload", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.User.Identity?.Name
                                 ?? context.Connection.RemoteIpAddress?.ToString()
                                 ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromHours(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.AddPolicy("messaging", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.User.Identity?.Name
                                 ?? context.Connection.RemoteIpAddress?.ToString()
                                 ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        return services;
    }
}
