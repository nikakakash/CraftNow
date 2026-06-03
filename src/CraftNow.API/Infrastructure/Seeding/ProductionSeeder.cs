using CraftNow.API.Data;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Infrastructure.Seeding;

/// <summary>
/// Idempotent production seed. Populates the marketplace with a dozen demo
/// craftsmen so day-one visitors don't see an empty browse page.
///
/// Invoke via <c>dotnet run --project src/CraftNow.API -- --seed</c>.
/// Re-running is safe — existing rows (matched by email) are left alone.
/// </summary>
public static class ProductionSeeder
{
    public static async Task<int> RunAsync(IServiceProvider services, ILogger logger)
    {
        var env = services.GetRequiredService<IHostEnvironment>();
        if (env.IsProduction())
        {
            logger.LogWarning(
                "Seed: refusing to run demo seeder in Production environment. " +
                "Set ASPNETCORE_ENVIRONMENT to Development or Staging to use --seed.");
            return 0;
        }

        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        // ---- Demo craftsmen -------------------------------------------------
        var seedCraftsmen = new (string Email, string First, string Last, string Phone, TradeType Trade, string Bio)[]
        {
            ("giorgi.plumber@craftnow.demo",    "\u10D2\u10D8\u10DD\u10E0\u10D2\u10D8",     "\u10D1\u10D4\u10E0\u10D8\u10EB\u10D4",    "+995555100001", TradeType.Plumber,       "15 \u10EC\u10DA\u10D8\u10D0\u10DC\u10D8 \u10D2\u10D0\u10DB\u10DD\u10EA\u10D3\u10D8\u10DA\u10D4\u10D1\u10D0 \u10E1\u10D0\u10DC\u10D7\u10D4\u10E5\u10DC\u10D8\u10D9\u10D8\u10E1 \u10E1\u10E4\u10D4\u10E0\u10DD\u10E8\u10D8."),
            ("nino.plumber@craftnow.demo",      "\u10DC\u10D8\u10DC\u10DD",     "\u10E5\u10D0\u10D5\u10D7\u10D0\u10E0\u10D0\u10EB\u10D4", "+995555100002", TradeType.Plumber,       "\u10D2\u10D0\u10D3\u10D0\u10E3\u10D3\u10D4\u10D1\u10D4\u10DA\u10D8 \u10DE\u10E0\u10DD\u10D1\u10DA\u10D4\u10DB\u10D4\u10D1\u10D8\u10E1 \u10E1\u10EC\u10E0\u10D0\u10E4\u10D8 \u10D0\u10E6\u10DB\u10DD\u10E4\u10EE\u10D5\u10E0\u10D0."),
            ("david.electric@craftnow.demo",    "\u10D3\u10D0\u10D5\u10D8\u10D7",    "\u10DA\u10DD\u10DB\u10D8\u10EB\u10D4",     "+995555100003", TradeType.Electrician,   "\u10D4\u10DA\u10D4\u10E5\u10E2\u10E0\u10DD\u10DB\u10D6\u10D8\u10D3\u10D5\u10D4\u10DA\u10D8 \u10E1\u10D0\u10EE\u10DA\u10D8\u10E1\u10D0 \u10D3\u10D0 \u10DD\u10E4\u10D8\u10E1\u10D8\u10E1\u10D7\u10D5\u10D8\u10E1."),
            ("tamar.electric@craftnow.demo",    "\u10D7\u10D0\u10DB\u10D0\u10E0",    "\u10DE\u10D0\u10E2\u10D0\u10E0\u10D8\u10EB\u10D4", "+995555100004", TradeType.Electrician,   "LED \u10D2\u10D0\u10DC\u10D0\u10D7\u10D4\u10D1\u10D8\u10E1, \u10D4\u10DA\u10E5\u10D0\u10D1\u10D4\u10DA\u10D4\u10D1\u10D8\u10E1 \u10DB\u10DD\u10DC\u10E2\u10D0\u10DF\u10D8."),
            ("luka.carpenter@craftnow.demo",    "\u10DA\u10E3\u10D9\u10D0",      "\u10DC\u10D0\u10D3\u10D8\u10E0\u10D0\u10EB\u10D4", "+995555100005", TradeType.Carpenter,     "\u10E1\u10D0\u10D9\u10E3\u10D7\u10D0\u10E0\u10D8 \u10D0\u10D5\u10D4\u10E7\u10D8\u10E1 \u10D3\u10D0 \u10D9\u10D0\u10E0\u10D0\u10D3\u10D4\u10D1\u10D8\u10E1 \u10E8\u10D4\u10D9\u10D4\u10D7\u10D4\u10D1\u10D0."),
            ("ana.carpenter@craftnow.demo",     "\u10D0\u10DC\u10D0",      "\u10D3\u10D5\u10D0\u10DA\u10D8\u10E8\u10D5\u10D8\u10DA\u10D8","+995555100006", TradeType.Carpenter,     "\u10D7\u10D0\u10D5\u10D8\u10E1\u10E3\u10E4\u10D0\u10DA\u10D8 \u10D3\u10D8\u10D6\u10D0\u10D8\u10DC\u10D8, \u10EE\u10D8\u10E1\u10D8\u10E1 \u10D2\u10D0\u10DB\u10DD\u10DC\u10D0\u10D9\u10D4\u10D7\u10D8 \u10DC\u10D0\u10EC\u10D0\u10E0\u10DB\u10DD\u10D4\u10D1\u10D8."),
            ("irakli.drain@craftnow.demo",      "\u10D8\u10E0\u10D0\u10D9\u10DA\u10D8",   "\u10D1\u10D4\u10E0\u10E3\u10D0\u10E8\u10D5\u10D8\u10DA\u10D8","+995555100007", TradeType.DrainCleaning, "\u10EC\u10E7\u10D0\u10DA\u10D8\u10E1 \u10DB\u10D8\u10DA\u10D4\u10D1\u10D8\u10E1 \u10D2\u10D0\u10EC\u10DB\u10D4\u10DC\u10D3\u10D0, \u10D2\u10D0\u10DB\u10D3\u10D8\u10DC\u10D0\u10E0\u10D4\u10DD\u10D1\u10D0 24/7."),
            ("natia.handy@craftnow.demo",       "\u10DC\u10D0\u10D7\u10D8\u10D0",    "\u10E8\u10D4\u10DC\u10D2\u10D4\u10DA\u10D8\u10D0","+995555100008", TradeType.Handyman,      "\u10E1\u10D0\u10EE\u10DA\u10D8\u10E1 \u10EC\u10D5\u10E0\u10D8\u10DA-\u10DE\u10D0\u10E2\u10D0\u10E0\u10D0 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8 \u10D3\u10D0 \u10DE\u10D0\u10E2\u10D0\u10E0\u10D0 \u10E0\u10D4\u10DB\u10DD\u10DC\u10E2\u10D8."),
            ("zurab.handy@craftnow.demo",       "\u10D6\u10E3\u10E0\u10D0\u10D1",    "\u10D7\u10D0\u10D5\u10D1\u10D4\u10E0\u10D8\u10EB\u10D4","+995555100009", TradeType.Handyman,      "\u10D9\u10D4\u10D3\u10DA\u10D4\u10D1\u10D8\u10E1 \u10DB\u10DD\u10DC\u10E2\u10D0\u10DF\u10D8, \u10D9\u10D0\u10E0\u10DC\u10D8\u10D6\u10D4\u10D1\u10D8, \u10E8\u10D4\u10E0\u10D4\u10DB\u10DD\u10DC\u10E2\u10D8."),
            ("lasha.hvac@craftnow.demo",        "\u10DA\u10D0\u10E8\u10D0",     "\u10EB\u10DC\u10D4\u10DA\u10D0\u10EB\u10D4",   "+995555100010", TradeType.HVAC,          "\u10D9\u10DD\u10DC\u10D3\u10D8\u10EA\u10D8\u10DD\u10DC\u10D4\u10E0\u10D4\u10D1\u10D8\u10E1 \u10DB\u10DD\u10DC\u10E2\u10D0\u10DF\u10D8 \u10D3\u10D0 \u10DB\u10DD\u10DB\u10E1\u10D0\u10EE\u10E3\u10E0\u10D4\u10D1\u10D0."),
            ("eka.finisher@craftnow.demo",      "\u10D4\u10D9\u10D0",       "\u10DB\u10D4\u10E2\u10E0\u10D4\u10D5\u10D4\u10DA\u10D8","+995555100011", TradeType.Finisher,      "\u10D2\u10D0\u10DB\u10DD\u10D2\u10DA\u10D4\u10D1\u10D8\u10E1 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8 — \u10E6\u10D4\u10DC\u10D2\u10D5\u10D0, \u10E8\u10DE\u10D0\u10DE\u10DA\u10D8\u10D0, \u10D3\u10D4\u10D9\u10DD\u10E0\u10D0\u10EA\u10D8\u10D0."),
            ("vako.finisher@craftnow.demo",     "\u10D5\u10D0\u10D9\u10DD",      "\u10D9\u10D5\u10D0\u10E0\u10D0\u10EA\u10EE\u10D4\u10DA\u10D8\u10D0","+995555100012", TradeType.Finisher,      "\u10DE\u10E0\u10DD\u10E4\u10D4\u10E1\u10D8\u10E3\u10DA\u10D8 \u10E0\u10D4\u10DB\u10DD\u10DC\u10E2\u10D8 \u10D3\u10D8\u10D6\u10D0\u10D8\u10DC\u10D8\u10E1 \u10DB\u10D8\u10EE\u10D4\u10D3\u10D5\u10D8\u10D7."),
        };

        int created = 0;
        foreach (var s in seedCraftsmen)
        {
            var existing = await userManager.FindByEmailAsync(s.Email);
            if (existing != null)
            {
                logger.LogInformation("Seed: {Email} already exists, skipping.", s.Email);
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = s.Email,
                Email = s.Email,
                FirstName = s.First,
                LastName = s.Last,
                PhoneNumber = s.Phone,
                Role = UserRole.Craftsman,
                TradeIds = [(int)s.Trade],
                Bio = s.Bio,
                IsAvailable = true,
                IsVerified = true,
                VerificationStatus = VerificationStatus.Approved,
                City = "\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8",
                EmailConfirmed = true,
            };

            var result = await userManager.CreateAsync(user, "Demo123!");
            if (!result.Succeeded)
            {
                logger.LogError(
                    "Seed: failed to create {Email}: {Errors}",
                    s.Email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                continue;
            }
            await userManager.AddToRoleAsync(user, "Craftsman");
            created++;
        }

        logger.LogInformation("Seed: {Created} demo craftsmen inserted.", created);

        // ---- Realistic craftsmen (50) with photos, bios, reviews --------
        var realistic = await RealisticSeeder.RunAsync(services, logger);

        logger.LogInformation("Seed complete. {Demo} demo + {Realistic} realistic craftsmen.",
            created, realistic);
        return created + realistic;
    }
}
