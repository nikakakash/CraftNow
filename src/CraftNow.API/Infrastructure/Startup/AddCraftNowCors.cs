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
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials());
        });

        return services;
    }
}
