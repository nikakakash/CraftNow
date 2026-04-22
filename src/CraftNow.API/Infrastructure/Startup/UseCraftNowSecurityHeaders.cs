namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Defense-in-depth response headers applied to every request:
/// MIME sniff disabled, framing denied, minimal referrer, no implicit sensor access,
/// and cross-domain Flash/Silverlight policy file disabled (legacy hardening).
/// D4: Content-Security-Policy closes the remaining XSS defense-in-depth gap.
/// </summary>
public static class CraftNowSecurityHeadersExtensions
{
    // D4: intentionally-minimal CSP. `script-src` is permissive to not break
    // Next.js hydration (which emits inline + eval-backed bootstrapping). The
    // high-value directives here are `frame-ancestors`, `object-src`, and
    // `base-uri` — they block the classic XSS escalation paths even when
    // `script-src` is loose.
    //
    // Follow-up ticket: tighten `script-src` via per-request nonces emitted
    // from a Next.js middleware. Docs:
    // https://nextjs.org/docs/app/building-your-application/configuring/content-security-policy
    // That requires forking how we serve the frontend and is deferred until
    // we add anything that depends on strict CSP (e.g. Sentry, analytics).
    private const string ContentSecurityPolicy =
        "default-src 'self'; " +
        "img-src 'self' data: https:; " +              // data: for inline SVG; https: for Unsplash placeholders
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' data: https://fonts.gstatic.com; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " +  // Next.js hydration
        "connect-src 'self' ws: wss:; " +              // SignalR over ws/wss
        "frame-ancestors 'none'; " +                   // modern replacement for X-Frame-Options
        "base-uri 'self'; " +
        "form-action 'self'; " +
        "object-src 'none'";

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
            headers["Content-Security-Policy"] = ContentSecurityPolicy;
            await next();
        });
    }
}
