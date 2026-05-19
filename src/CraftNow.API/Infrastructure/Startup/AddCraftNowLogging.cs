using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// Serilog wiring: a console-only bootstrap logger for the brief window before DI
/// is built, then the real logger pulled from <c>appsettings</c> and services.
/// Production emits compact JSON to stdout (log shippers) plus a rolling file.
/// Dev stays human-readable on the console.
/// </summary>
public static class CraftNowLoggingExtensions
{
    /// <summary>
    /// Installs the Serilog bootstrap logger. Call once before <see cref="WebApplication.CreateBuilder"/>.
    /// </summary>
    public static void InstallBootstrapLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateBootstrapLogger();
    }

    public static WebApplicationBuilder AddCraftNowLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Application", "CraftNow.API")
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning);

            if (context.HostingEnvironment.IsDevelopment())
            {
                configuration.WriteTo.Console();
            }
            else
            {
                // Compact JSON lines: one structured event per line, suitable for log shippers
                // (Application Insights, Seq, Loki, Datadog, etc).
                configuration.WriteTo.Console(new CompactJsonFormatter());
                configuration.WriteTo.File(
                    new CompactJsonFormatter(),
                    path: "logs/craftnow-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14,
                    fileSizeLimitBytes: 50 * 1024 * 1024,
                    rollOnFileSizeLimit: true);
            }
        });

        return builder;
    }

    public static WebApplication UseCraftNowRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (httpContext, elapsed, ex) =>
                ex != null ? LogEventLevel.Error
                : httpContext.Response.StatusCode >= 500 ? LogEventLevel.Error
                : httpContext.Response.StatusCode >= 400 ? LogEventLevel.Warning
                : LogEventLevel.Information;
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
                diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
                diagnosticContext.Set("UserId", httpContext.User?.Identity?.Name ?? "anonymous");
                diagnosticContext.Set("TraceId", System.Diagnostics.Activity.Current?.Id ?? httpContext.TraceIdentifier);
                if (httpContext.Response.Headers.TryGetValue("X-Correlation-Id", out var cid))
                    diagnosticContext.Set("CorrelationId", cid.ToString());
            };
        });
        return app;
    }
}
