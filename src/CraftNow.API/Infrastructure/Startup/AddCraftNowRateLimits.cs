using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Rate-limit configuration. Two layers:
/// <list type="bullet">
///   <item><b>Global limiter</b> — applies to every request. 200 req/min per
///     authenticated user (or per IP if anonymous). Catches a stolen JWT
///     hammering reads, a misbehaving SPA, or a script enumerating
///     paginated endpoints. Tuned generously enough that normal browsing
///     (page load + chat poll + presence heartbeat) doesn't trip it.
///     SignalR hubs, Swagger, and static uploads are exempt — long-lived
///     WS connections would otherwise burn the per-minute budget on
///     internal frames, and OpenAPI tooling shouldn't get throttled.</item>
///   <item><b>Named policies</b> attached via <c>[EnableRateLimiting("name")]</c>:
///     <c>auth</c>, <c>register</c>, <c>public-read</c>, <c>upload</c>,
///     <c>messaging</c>. These stack ON TOP of the global limiter — both must
///     allow the request.</item>
/// </list>
/// All return 429 on overflow; none queue (QueueLimit = 0).
/// </summary>
public static class CraftNowRateLimitsExtensions
{
    public static IServiceCollection AddCraftNowRateLimits(this IServiceCollection services, IHostEnvironment environment)
    {
        // In Development the strict auth/register limits make manual testing
        // painful (a few registration retries trip a 5-minute lockout). Relax
        // them locally; production keeps the tight, abuse-resistant values.
        var isDev = environment.IsDevelopment();
        var authPermit = isDev ? 100 : 5;
        var registerPermit = isDev ? 100 : 3;

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // OnRejected runs once per rejected request and is responsible for
            // shaping the 429 response. Without this hook the framework just
            // sends a status code with no body and no Retry-After header,
            // leaving clients no signal to back off intelligently.
            //
            // We do three things here:
            //   1. Emit `Retry-After: <seconds>` per RFC 6585. The lease
            //      exposes the wait time as TimeSpan metadata; we round up.
            //   2. Write a small JSON body so apiFetch's existing
            //      `body.error` path picks it up without special casing,
            //      and so any future programmatic consumer has structured
            //      data to read.
            //   3. Log at Warning level. Rejections aren't errors per se but
            //      a sustained pattern is exactly the signal we want
            //      surfacing in dashboards (abuse, runaway client loop).
            options.OnRejected = async (context, cancellationToken) =>
            {
                var retryAfterSeconds = 60;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                {
                    // Round up so a 0.1s sub-window doesn't render as "0".
                    retryAfterSeconds = (int)Math.Ceiling(retry.TotalSeconds);
                    if (retryAfterSeconds < 1) retryAfterSeconds = 1;
                }

                var http = context.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                http.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                http.Response.ContentType = "application/json";

                var partitionKey =
                    http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? http.Connection.RemoteIpAddress?.ToString()
                    ?? "anon";

                var logger = http.RequestServices
                    .GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                logger?.CreateLogger("CraftNow.RateLimit").LogWarning(
                    "Rate limit hit: {Method} {Path} key={Key} retryAfter={RetryAfter}s",
                    http.Request.Method, http.Request.Path, partitionKey, retryAfterSeconds);

                await http.Response.WriteAsJsonAsync(new
                {
                    error = "Too many requests. Please slow down and try again shortly.",
                    retryAfter = retryAfterSeconds,
                }, cancellationToken);
            };

            // Global limiter — runs on every request. Per-user when
            // authenticated (NameIdentifier = the Guid), per-IP otherwise.
            // 200/min is comfortably above normal SPA traffic (page nav +
            // chat-unread poll every 30s + presence heartbeat every 5m =
            // well under 100/min) but cuts off scripts that try to scrape
            // an authenticated endpoint at full speed.
            //
            // Exempt paths:
            //   - /hubs/*    : SignalR negotiate + WebSocket frames. The
            //                  long-lived connection would otherwise eat
            //                  the per-minute budget on internal pings.
            //   - /swagger/* : OpenAPI explorer / docs.
            //   - /uploads/* : static files served from wwwroot.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith("/hubs/", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                {
                    return RateLimitPartition.GetNoLimiter<string>("exempt");
                }

                var partitionKey =
                    context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.Connection.RemoteIpAddress?.ToString()
                    ?? "anon";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 200,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true,
                    });
            });

            options.AddPolicy("auth", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermit,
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
            // spam accounts per day. 3 per 5 minutes allows a human to retry
            // after a validation error while still requiring a botnet to abuse.
            options.AddPolicy("register", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = registerPermit,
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
