using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Hubs;
using CraftNow.API.Infrastructure.Email;
using CraftNow.API.Infrastructure.ErrorHandling;
using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Infrastructure.Security;
using CraftNow.API.Infrastructure.Startup;
using CraftNow.API.Infrastructure.Storage;
using Serilog;

// Npgsql treats `DateTime` with Unspecified kind as UTC — without this, saving
// Unspecified timestamps throws at write time. Keep as the very first line.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

CraftNowLoggingExtensions.InstallBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.AddCraftNowLogging();

    // H2: fail loud, fail early on obviously-unsafe secrets in non-Development.
    // These guards are the last line of defence against someone shipping the
    // repo's DEV-labeled JWT key or the `Admin123!` seed password to prod.
    // In Development, both are allowed so local work isn't disrupted.
    if (!builder.Environment.IsDevelopment())
    {
        var jwtKey = builder.Configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.StartsWith("DEV-", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Jwt:Key is missing or uses the DEV-ONLY placeholder in {builder.Environment.EnvironmentName}. " +
                "Set a strong production key via the Jwt__Key environment variable before startup.");
        }

        var adminPassword = builder.Configuration["Admin:InitialPassword"];
        // Allow unset (admin seed just skips). Reject known-weak placeholders.
        var weakAdminPasswords = new[] { "Admin123!", "admin123", "password", "changeme", "CHANGE_ME_FIRST_LOGIN" };
        if (!string.IsNullOrWhiteSpace(adminPassword) &&
            weakAdminPasswords.Contains(adminPassword, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Admin:InitialPassword is a known-weak placeholder ('{adminPassword}') in {builder.Environment.EnvironmentName}. " +
                "Set a real password via the Admin__InitialPassword environment variable, or omit it to skip admin seeding.");
        }
    }

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    builder.Services.AddCraftNowAuth(builder.Configuration);
    builder.Services.AddCraftNowServices();

    // Pluggable infrastructure (selector driven by config; default = local + console + no-op).
    builder.Services.AddFileStorage(builder.Configuration);
    builder.Services.AddEmailSender(builder.Configuration);
    builder.Services.AddPaymentGateway(builder.Configuration);

    builder.Services.AddSignalR();
    builder.Services.AddControllers();
    builder.Services.AddCraftNowSwagger();
    builder.Services.AddProblemDetails(options =>
    {
        options.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Extensions["traceId"] =
                System.Diagnostics.Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;
            ctx.ProblemDetails.Extensions["requestId"] = ctx.HttpContext.TraceIdentifier;
        };
    });
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddCraftNowCors(builder.Configuration);
    builder.Services.AddCraftNowRateLimits(builder.Environment);

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ApplicationDbContext>(name: "database", tags: ["ready"]);

    builder.Services.AddHsts(options =>
    {
        options.IncludeSubDomains = true;
        options.Preload = true;
        options.MaxAge = TimeSpan.FromDays(365);
    });

    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    {
        // Slight slack above FilesController's 5MB check to give a clean 400 rather than a form-parse error.
        options.MultipartBodyLengthLimit = 6 * 1024 * 1024;
    });

    var app = builder.Build();

    // `dotnet run -- --seed`: populate demo data and exit.
    if (await app.TryRunDemoSeedAsync(args)) return;

    await app.SeedRolesAndAdminAsync();

    // --- HTTP pipeline: order matters. Read top-to-bottom. ---------------
    app.UseForwardedHeaders();
    app.UseMiddleware<CraftNow.API.Infrastructure.Security.CorrelationIdMiddleware>();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseCraftNowRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    app.UseCraftNowSecurityHeaders();
    app.UseCors(CraftNowCorsExtensions.FrontendPolicy);
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            if (ctx.File.PhysicalPath?.Contains("uploads") == true)
                ctx.Context.Response.Headers.ContentDisposition = "attachment";
        }
    });
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseMiddleware<BanEnforcementMiddleware>();
    app.UseAuthorization();

    app.MapHealthChecks("/healthz");
    app.MapHealthChecks("/readyz", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });
    app.MapControllers();
    app.MapHub<ChatHub>("/hubs/chat");

    Log.Information("Starting CraftNow.API ({Environment})", app.Environment.EnvironmentName);
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "CraftNow.API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Expose Program for WebApplicationFactory in integration tests.
public partial class Program { }
