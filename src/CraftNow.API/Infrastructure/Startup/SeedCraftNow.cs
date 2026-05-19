using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Seeding;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Infrastructure.Startup;

/// <summary>
/// On-startup seeding: ensures the three Identity roles exist and bootstraps
/// a single admin account from configuration when it's missing. The admin is
/// created with <c>MustChangePassword</c> so the initial password only works once.
/// <para>
/// Also exposes a <c>--seed</c> CLI entry point that populates demo data via
/// <see cref="ProductionSeeder"/> and exits, used by local dev and CI.
/// </para>
/// </summary>
public static class SeedCraftNowExtensions
{
    private static readonly string[] Roles = ["Customer", "Craftsman", "Admin"];

    /// <summary>Handles the optional <c>--seed</c> arg. Returns true if the app should exit after seeding.</summary>
    public static async Task<bool> TryRunDemoSeedAsync(this WebApplication app, string[] args)
    {
        if (!args.Any(a => a.Equals("--seed", StringComparison.OrdinalIgnoreCase)))
            return false;

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        await EnsureRolesAsync(scope.ServiceProvider);
        await ProductionSeeder.RunAsync(scope.ServiceProvider, logger);
        return true;
    }

    /// <summary>Idempotent: safe to call on every app start.</summary>
    public static async Task SeedRolesAndAdminAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        await EnsureRolesAsync(scope.ServiceProvider);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        var adminEmail = config["Admin:Email"];
        var adminInitialPassword = config["Admin:InitialPassword"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminInitialPassword))
        {
            logger.LogWarning(
                "Admin:Email and/or Admin:InitialPassword not configured. Skipping admin seed. " +
                "Set these via user-secrets (dev) or environment variables (prod) to auto-seed the admin account.");
            return;
        }

        if (await userManager.FindByEmailAsync(adminEmail) is not null) return;

        var adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FirstName = "Admin",
            LastName = "CraftNow",
            Role = UserRole.Admin,
            EmailConfirmed = true,
            PhoneNumber = config["Admin:PhoneNumber"] ?? "+995500000000",
            MustChangePassword = true,
        };
        var result = await userManager.CreateAsync(adminUser, adminInitialPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
            logger.LogInformation(
                "Seeded initial admin {Email}. MustChangePassword flag set; rotate password after first login.",
                adminEmail);
        }
        else
        {
            logger.LogError(
                "Failed to seed admin {Email}: {Errors}",
                adminEmail,
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }

    private static async Task EnsureRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }
    }
}
