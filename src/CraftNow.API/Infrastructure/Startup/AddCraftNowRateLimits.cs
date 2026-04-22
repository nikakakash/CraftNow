using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Named rate-limit policies attached via <c>[EnableRateLimiting("name")]</c>:
/// <list type="bullet">
///   <item><c>auth</c> — 5 req/min per IP on anonymous auth endpoints.</item>
///   <item><c>register</c> — M4: 1 registration per 5 min per IP. Stricter
///     than <c>auth</c> to raise the cost of spam-account botnets. Stacks
///     with <c>auth</c>'s per-IP ceiling.</item>
///   <item><c>public-read</c> — M2: 30 req/min per IP for anonymous
///     enumeration-prone GETs (e.g. <c>/craftsmen/map</c>). Lets a legitimate
///     map-browsing visitor refresh liberally, but kills scrapers polling
///     every second.</item>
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

            // M4: stricter than `auth` so one IP can't create thousands of
            // spam accounts per day. 1 per 5 minutes is tight enough to need
            // a botnet to abuse.
            options.AddPolicy("register", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 1,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            // M2: public enumeration-prone GETs. Tuned so a user browsing the
            // map can zoom/pan freely (each move triggers ~1-2 requests) but
            // a script polling every second gets cut off after 30s.
            options.AddPolicy("public-read", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anon",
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
