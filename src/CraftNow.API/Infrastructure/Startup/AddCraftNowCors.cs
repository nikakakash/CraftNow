namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Single named policy (<c>Frontend</c>) driven by <c>Cors:AllowedOrigins</c>. Credentials
/// are allowed so the browser can attach cookies / auth headers on cross-origin requests.
/// </summary>
public static class CraftNowCorsExtensions
{
    public const string FrontendPolicy = "Frontend";

    public static IServiceCollection AddCraftNowCors(this IServiceCollection services, IConfiguration config)
    {
        var allowedOrigins = config
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? ["http://localhost:3000"];

        services.AddCors(options =>
        {
            options.AddPolicy(FrontendPolicy, policy =>
                policy.WithOrigins(allowedOrigins)
                      // M20: enumerate methods + headers instead of AllowAny*.
                      // The origin list was already strict, but a wide-open
                      // preflight surface compounds any future XSS — limiting
                      // to what the frontend actually uses narrows the blast
                      // radius without cost. Add to these arrays deliberately.
                      .WithMethods("GET", "POST", "PATCH", "PUT", "DELETE", "OPTIONS")
                      .WithHeaders(
                          "Authorization",
                          "Content-Type",
                          "Accept",
                          "X-Requested-With")
                      .AllowCredentials());
        });

        return services;
    }
}
