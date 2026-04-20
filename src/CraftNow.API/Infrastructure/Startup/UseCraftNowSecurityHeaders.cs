namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Defense-in-depth response headers applied to every request:
/// MIME sniff disabled, framing denied, minimal referrer, no implicit sensor access,
/// and cross-domain Flash/Silverlight policy file disabled (legacy hardening).
/// </summary>
public static class CraftNowSecurityHeadersExtensions
{
    public static IApplicationBuilder UseCraftNowSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            await next();
        });
    }
}
