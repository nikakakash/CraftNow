using CraftNow.API.Data;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Infrastructure.Seeding;

/// <summary>
/// Seeds 50 realistic craftsmen with Georgian names, Unsplash photos, detailed
/// bios, portfolio images, hourly rates, and reviews from fake customers.
/// Designed to make the marketplace look populated and credible on day one.
///
/// Idempotent: checks by email before inserting. Safe to re-run.
/// Called from <see cref="ProductionSeeder"/> after the 12 demo craftsmen.
/// </summary>
public static class RealisticSeeder
{
    // Deterministic RNG for reproducible "random" distribution of reviews, ratings, etc.
    private static readonly Random Rng = new(20260530);

    public static async Task<int> RunAsync(IServiceProvider services, ILogger logger)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var customers = await SeedCustomersAsync(db, userManager, logger);
        var craftsmen = await SeedCraftsmenAsync(db, userManager, logger);
        await SeedBookingsAndReviewsAsync(db, customers, craftsmen, logger);

        return craftsmen.Count;
    }

    // ── Customers (review authors) ──────────────────────────────────────

    private static async Task<List<ApplicationUser>> SeedCustomersAsync(
        ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var result = new List<ApplicationUser>();

        foreach (var (i, c) in CustomerData.Select((c, i) => (i, c)))
        {
            var email = $"{Transliterate(c.First)}.customer{i + 1}@craftnow.demo";
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                result.Add(existing);
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = c.First,
                LastName = c.Last,
                PhoneNumber = $"+99555530{(i + 1):D4}",
                Role = UserRole.Customer,
                City = "თბილისი", // თბილისი
                EmailConfirmed = true,
            };

            var res = await userManager.CreateAsync(user, "Demo123!");
            if (!res.Succeeded)
            {
                logger.LogError("RealisticSeeder: failed to create customer {Email}: {Errors}",
                    email, string.Join(", ", res.Errors.Select(e => e.Description)));
                continue;
            }
            await userManager.AddToRoleAsync(user, "Customer");
            result.Add(user);
        }

        logger.LogInformation("RealisticSeeder: {Count} fake customers ready.", result.Count);
        return result;
    }

    // ── Craftsmen ────────────────────────────────────────────────────────

    private static async Task<List<ApplicationUser>> SeedCraftsmenAsync(
        ApplicationDbContext db, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var result = new List<ApplicationUser>();
        int created = 0;

        foreach (var (i, c) in CraftsmanData.Select((c, i) => (i, c)))
        {
            var email = $"{Transliterate(c.First)}.{c.Trade.ToString().ToLower()}{i + 1}@craftnow.demo";
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                result.Add(existing);
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = c.First,
                LastName = c.Last,
                PhoneNumber = $"+99555520{(i + 1):D4}",
                Role = UserRole.Craftsman,
                TradeIds = [(int)c.Trade],
                Bio = c.Bio,
                ProfilePhotoUrl = c.PhotoUrl,
                PortfolioUrls = c.PortfolioUrls.ToList(),
                HourlyRate = c.HourlyRate,
                IsAvailable = c.IsAvailable,
                IsVerified = true,
                VerificationStatus = VerificationStatus.Approved,
                City = "თბილისი", // თბილისი
                ServiceLatitude = c.Lat,
                ServiceLongitude = c.Lng,
                MapPresenceMode = MapPresenceMode.Static,
                EmailConfirmed = true,
            };

            var res = await userManager.CreateAsync(user, "Demo123!");
            if (!res.Succeeded)
            {
                logger.LogError("RealisticSeeder: failed to create craftsman {Email}: {Errors}",
                    email, string.Join(", ", res.Errors.Select(e => e.Description)));
                continue;
            }
            await userManager.AddToRoleAsync(user, "Craftsman");
            result.Add(user);
            created++;
        }

        logger.LogInformation("RealisticSeeder: {Created} new craftsmen inserted (total {Total} ready).",
            created, result.Count);
        return result;
    }

    // ── Bookings + Reviews ──────────────────────────────────────────────

    private static async Task SeedBookingsAndReviewsAsync(
        ApplicationDbContext db, List<ApplicationUser> customers, List<ApplicationUser> craftsmen, ILogger logger)
    {
        // Check if reviews are already seeded (idempotent)
        var existingReviewCount = await db.Reviews
            .IgnoreQueryFilters()
            .CountAsync(r => r.Craftsman != null &&
                craftsmen.Select(c => c.Id).Contains(r.CraftsmanId));
        if (existingReviewCount > 0)
        {
            logger.LogInformation("RealisticSeeder: reviews already exist ({Count}), skipping.", existingReviewCount);
            return;
        }

        int reviewCount = 0;
        var rng = Rng; // Local ref for clarity

        foreach (var craftsman in craftsmen)
        {
            // 3-8 reviews per craftsman
            var numReviews = rng.Next(3, 9);

            for (int r = 0; r < numReviews; r++)
            {
                var customer = customers[rng.Next(customers.Count)];
                var daysAgo = rng.Next(7, 180);
                var bookingDate = DateTime.UtcNow.AddDays(-daysAgo);

                // Create a completed booking to satisfy review authorization
                var booking = new Booking
                {
                    Id = Guid.NewGuid(),
                    CustomerId = customer.Id,
                    CraftsmanId = craftsman.Id,
                    TradeType = (TradeType)craftsman.TradeIds[0],
                    Description = BookingDescriptions[rng.Next(BookingDescriptions.Length)],
                    Status = BookingStatus.Completed,
                    PreferredDate = bookingDate,
                    CreatedAt = bookingDate.AddDays(-2),
                    UpdatedAt = bookingDate,
                };
                db.Bookings.Add(booking);

                // Weighted rating: mostly 4-5, some 3, rare 2
                var rating = WeightedRating(rng);

                var review = new Review
                {
                    Id = Guid.NewGuid(),
                    ReviewerId = customer.Id,
                    CraftsmanId = craftsman.Id,
                    BookingId = booking.Id,
                    Rating = rating,
                    Comment = rating >= 4
                        ? PositiveComments[rng.Next(PositiveComments.Length)]
                        : NeutralComments[rng.Next(NeutralComments.Length)],
                    CreatedAt = bookingDate.AddDays(rng.Next(1, 5)),
                };
                db.Reviews.Add(review);
                reviewCount++;
            }
        }

        await db.SaveChangesAsync();
        logger.LogInformation("RealisticSeeder: {Count} reviews seeded across {Craftsmen} craftsmen.",
            reviewCount, craftsmen.Count);
    }

    private static int WeightedRating(Random rng)
    {
        var roll = rng.Next(100);
        if (roll < 40) return 5;  // 40%
        if (roll < 75) return 4;  // 35%
        if (roll < 90) return 3;  // 15%
        return 2;                  // 10%
    }

    // ── Transliteration (Georgian → Latin, for email addresses) ─────────

    private static string Transliterate(string georgian)
    {
        var map = new Dictionary<char, string>
        {
            ['ა'] = "a",   // ა
            ['ბ'] = "b",   // ბ
            ['გ'] = "g",   // გ
            ['დ'] = "d",   // დ
            ['ე'] = "e",   // ე
            ['ვ'] = "v",   // ვ
            ['ზ'] = "z",   // ზ
            ['თ'] = "t",   // თ
            ['ი'] = "i",   // ი
            ['კ'] = "k",   // კ
            ['ლ'] = "l",   // ლ
            ['მ'] = "m",   // მ
            ['ნ'] = "n",   // ნ
            ['ო'] = "o",   // ო
            ['პ'] = "p",   // პ
            ['ჟ'] = "zh",  // ჟ
            ['რ'] = "r",   // რ
            ['ს'] = "s",   // ს
            ['ტ'] = "t",   // ტ
            ['უ'] = "u",   // უ
            ['ფ'] = "p",   // ფ
            ['ქ'] = "k",   // ქ
            ['ღ'] = "gh",  // ღ
            ['ყ'] = "q",   // ყ
            ['შ'] = "sh",  // შ
            ['ჩ'] = "ch",  // ჩ
            ['ც'] = "ts",  // ც
            ['ძ'] = "dz",  // ძ
            ['წ'] = "ts",  // წ
            ['ჭ'] = "ch",  // ჭ
            ['ხ'] = "kh",  // ხ
            ['ჯ'] = "j",   // ჯ
            ['ჰ'] = "h",   // ჰ
        };
        return string.Concat(georgian.Select(c => map.GetValueOrDefault(c, c.ToString()))).ToLower();
    }

    // ═══════════════════════════════════════════════════════════════════
    //  DATA
    // ═══════════════════════════════════════════════════════════════════

    private static readonly (string First, string Last)[] CustomerData =
    [
        ("მარიამი", "გიორგაძე"), // მარიამი გიორგაძე
        ("ლევანი", "ბაქრაძე"),              // ლევანი ბაქრაძე
        ("სოფო", "კობახიძე"),                    // სოფო კობახიძე
        ("გიგა", "მაისურაძე"),             // გიგა მაისურაძე
        ("ხათია", "დარჩია"),                         // ხათია დარჩია
        ("შოთა", "ზარანდია"),                   // შოთა ზარანდია
        ("ელენე", "სურმანიძე"),       // ელენე სურმანიძე
        ("ბექა", "კაკაბაძე"),                   // ბექა კაკაბაძე
        ("ნანა", "ჭანტურია"),                   // ნანა ჭანტურია
        ("ილია", "ხარაიშვილი"),      // ილია ხარაიშვილი
        ("მაია", "გელაშვილი"),             // მაია გელაშვილი
        ("რატი", "კაპანაძე"),                   // რატი კაპანაძე
        ("თეა", "ხუციშვილი"),                   // თეა ხუციშვილი
        ("სანდრო", "ჩხეიძე"),                   // სანდრო ჩხეიძე
        ("დარეჟანი", "წულუკიძე"), // დარეჯანი წულუკიძე
        ("ვახთანგი", "ჟაფარიძე"), // ვახტანგი ჯაფარიძე
        ("ირინა", "წიკლაური"),             // ირინა წიკლაური
        ("გოგი", "გოგიჩაიშვილი"), // გოგი გოგიჩაიშვილი
        ("მანანა", "ბერიძე"),                   // მანანა ბერიძე
        ("თორნიკე", "ლომიძე"),             // თორნიკე ლომიძე
    ];

    // Unsplash photo helper — consistent crop for profile photos
    private static string Portrait(string id) =>
        $"https://images.unsplash.com/photo-{id}?w=400&h=500&fit=crop&crop=face";

    // Consistent crop for portfolio/work photos
    private static string Work(string id) =>
        $"https://images.unsplash.com/photo-{id}?w=800&h=600&fit=crop";

    // ── Portfolio photo pools by trade ───────────────────────────────────

    private static readonly string[] PlumbingPhotos =
    [
        Work("1584622650111-993a426fbf0a"), // modern bathroom
        Work("1552321554-5fefe8c9ef14"), // bathroom renovation
        Work("1620626011761-996317b8d101"), // plumbing pipes
        Work("1585704032915-c3400ca199e7"), // bathroom fixtures
        Work("1507089947368-19c1da9775ae"), // kitchen sink
        Work("1613545325278-f24b0cae1224"), // water heater
        Work("1604709177225-055f99402ea3"), // bathroom tiles
        Work("1600566753086-00f18fb6b3ea"), // modern shower
    ];

    private static readonly string[] ElectricalPhotos =
    [
        Work("1621905251189-08b45d6a269e"), // electrical panel
        Work("1558618666-fcd25c85f82e"),    // wiring work
        Work("1565538810643-b5bdb714032a"), // light fixtures
        Work("1513694203232-719a280e022f"), // modern lighting
        Work("1524484485831-a92ffc0de03f"), // chandelier install
        Work("1493809842364-78f1e9e5cff4"), // ceiling lights
        Work("1558002038-1055907df827"),    // smart home panel
        Work("1497366216548-37526070297c"), // interior lighting
    ];

    private static readonly string[] CarpentryPhotos =
    [
        Work("1600585152220-90363fe7e115"), // kitchen cabinets
        Work("1588854337236-6889d631faa8"), // custom furniture
        Work("1555041469-a586c61ea9bc"),    // wood workshop
        Work("1618221195710-dd6b41faaea6"), // wooden shelves
        Work("1556228453-efd6c1ff04f6"),    // custom closet
        Work("1560448204-e02f11c3d0e2"),    // wooden door
        Work("1595428774223-ef52624120d2"), // deck/patio
        Work("1600210491369-e753d80a41f3"), // wooden staircase
    ];

    private static readonly string[] FinisherPhotos =
    [
        Work("1562259949-e8e7689e3f0a"), // painted room
        Work("1600607687939-ce8a6c25118c"), // wallpaper
        Work("1600566753190-17f0baa2a6c3"), // tiled floor
        Work("1600585154340-be6161a56a0c"), // renovated living room
        Work("1616486338812-3dadae4b4ace"), // modern wall finish
        Work("1600210491892-49e5e14cf36e"), // plastered walls
        Work("1600573472550-8090b5e0745e"), // floor tiling
        Work("1615529328331-f8917597711f"), // decorative wall
    ];

    private static readonly string[] HandymanPhotos =
    [
        Work("1581783898377-1c85bf937427"), // tool collection
        Work("1572981779307-38b8cabb2407"), // furniture assembly
        Work("1621274403997-37aace184f49"), // shelf mounting
        Work("1558618666-fcd25c85f82e"),    // home repair
        Work("1504148455328-c376907d081c"), // painting
        Work("1513694203232-719a280e022f"), // light installation
        Work("1603796846097-bee99e4a601f"), // door repair
        Work("1600585154526-990dced4db0d"), // general renovation
    ];

    private static readonly string[] HvacPhotos =
    [
        Work("1585771724684-38269d6639fd"), // AC unit exterior
        Work("1631545806609-45755b0b4cee"), // HVAC ductwork
        Work("1600607687644-c7171b42498f"), // air conditioning
        Work("1585771724684-38269d6639fd"), // outdoor unit
        Work("1558002038-1055907df827"),    // thermostat
        Work("1600585154340-be6161a56a0c"), // ventilated room
    ];

    private static readonly string[] DrainPhotos =
    [
        Work("1504148455328-c376907d081c"), // drain work
        Work("1585704032915-c3400ca199e7"), // bathroom drain
        Work("1507089947368-19c1da9775ae"), // kitchen plumbing
        Work("1584622650111-993a426fbf0a"), // pipe system
        Work("1600566753086-00f18fb6b3ea"), // shower drain
        Work("1620626011761-996317b8d101"), // sewer pipes
    ];

    private static string[] PortfolioFor(TradeType t) => t switch
    {
        TradeType.Plumber => PlumbingPhotos,
        TradeType.Electrician => ElectricalPhotos,
        TradeType.Carpenter => CarpentryPhotos,
        TradeType.Finisher => FinisherPhotos,
        TradeType.Handyman => HandymanPhotos,
        TradeType.HVAC => HvacPhotos,
        TradeType.DrainCleaning => DrainPhotos,
        _ => PlumbingPhotos,
    };

    private static string[] PickPortfolio(TradeType trade, int craftsmanIndex)
    {
        var pool = PortfolioFor(trade);
        var count = 3 + (craftsmanIndex % 4); // 3-6 photos
        return pool.OrderBy(_ => Rng.Next()).Take(Math.Min(count, pool.Length)).ToArray();
    }

    // ── Craftsman data ──────────────────────────────────────────────────

    private record CraftsmanSeed(
        string First, string Last, TradeType Trade, string Bio,
        string PhotoUrl, string[] PortfolioUrls, decimal HourlyRate,
        bool IsAvailable, double Lat, double Lng);

    private static readonly CraftsmanSeed[] CraftsmanData = BuildCraftsmanData();

    private static CraftsmanSeed[] BuildCraftsmanData()
    {
        // Georgian names with trades, bios, and locations
        var raw = new (string First, string Last, TradeType Trade, string Bio, string PhotoId, decimal Rate, bool Avail, double Lat, double Lng)[]
        {
            // ── Plumbers (8) ──
            ("გიორგი", "მელაძე",     TradeType.Plumber,
                "სანთექნიკის სფეროში 12 წლიანი გამოცდილება. ვმუშაობ საბურთალოსა და ვაკეში. გაჟონვა და გარანტია.",
                "1507003211169-0a1dd7228f2d", 35m, true, 41.7150, 44.7450),
            ("ნინო", "ჟაფარიძე",      TradeType.Plumber,
                "სააბაზანო სისთემების მონტაჟი და შეკეთება. გადაუდებელი სერვისი 24/7.",
                "1494790108377-be9c29b29330", 30m, true, 41.7100, 44.7700),
            ("დავით", "კაპანაძე", TradeType.Plumber,
                "სანთექნიკა მესამე თაობის. ტუალეტის, სამზარეულოს და აბაზანის მონტაჟი.",
                "1500648767791-00dcc994a43e", 40m, true, 41.7290, 44.7790),
            ("თამარ", "წიკლაური", TradeType.Plumber,
                "სააბაზანო რემონტი და ახალი მონტაჟები. 8 წლის გამოცდილება.",
                "1438761681033-6461ffad8d80", 28m, true, 41.7700, 44.8100),
            ("ალექსანდრე", "ბერიძე", TradeType.Plumber,
                "წყალგაყვანილობის სპეციალისტი. თბილისის ყველა რაიონში ვმუშაობ.",
                "1506794778202-cad84cf45f1d", 45m, true, 41.6930, 44.8050),
            ("ეკა", "გელაშვილი",      TradeType.Plumber,
                "მილების სისთემები, ბოილერები, წყალგაყვანილობა. ხარისხიანი მასალები.",
                "1534528741775-53994a69daeb", 32m, true, 41.7400, 44.7900),
            ("ბესო", "ლომიძე",                   TradeType.Plumber,
                "გამდინარეობა და გაჟონვა. მოვიდა დროზე, ვაკეთებ ხარისხიან სამუშაოს.",
                "1472099645785-5658abf4ff4e", 25m, true, 41.6920, 44.8010),
            ("ქეთი", "ჩხეიძე",                   TradeType.Plumber,
                "სანთექნიკა 20 წლის გამოცდილებით. სპეციალიზაცია სააბაზანო ობიექტებზე.",
                "1544005313-94ddf0286df2", 50m, false, 41.7050, 44.8300),

            // ── Electricians (8) ──
            ("ირაკლი", "ხარაიშვილი", TradeType.Electrician,
                "ელექტრიკოსი 15 წლის გამოცდილებით. სახლის და ოფისის ელექტრომონტაჟი.",
                "1560250097-0b93528c311a", 45m, true, 41.7180, 44.7520),
            ("ნათია", "კობახიძე", TradeType.Electrician,
                "LED განათების მონტაჟი, ელქაბელების გაყვანა, სმარტ სახლის სისთემები.",
                "1573496359142-b8d87734a5a2", 40m, true, 41.7060, 44.7680),
            ("ლუკა", "თავბერიძე", TradeType.Electrician,
                "ელექტრო ფარების მონტაჟი და გადაყვანა. სერტიფიცირებული სპეციალისტი.",
                "1519085360753-af0119f7cbe7", 55m, true, 41.7320, 44.7830),
            ("ანა", "მაისურაძე",      TradeType.Electrician,
                "სახლისა და კომერციული ობიექტების ელექტრომონტაჟი. საგარანტიო მომსახურება.",
                "1580489944761-15a19d654956", 38m, true, 41.7500, 44.7500),
            ("ზურაბ", "გიორგაძე", TradeType.Electrician,
                "ელექტრიკოსი მესამე თაობის. ახალი მშენებლობების ელექტროგაყვანილობა.",
                "1566492031773-4f4e44671857", 60m, true, 41.6850, 44.8100),
            ("მარიამი", "ნადირაძე", TradeType.Electrician,
                "ელექტრო გაყვანილობა და მონტაჟი. ვმუშაობ დიდუბეში და გლდანში.",
                "1531746020798-e6953c6d8e04", 35m, true, 41.7290, 44.7790),
            ("კახა", "ბაქრაძე",            TradeType.Electrician,
                "სოლარული პანელების მონტაჟი და ენერგოეფექტურობა.",
                "1552058544-f2b08422138a", 50m, false, 41.7150, 44.7750),
            ("თორნიკე", "ძნელაძე", TradeType.Electrician,
                "ელექტროგაყვანილობა და რემონტი. 10 წლის გამოცდილება თბილისში.",
                "1568602471122-7832951cc4c5", 42m, true, 41.6930, 44.8110),

            // ── Carpenters (7) ──
            ("შოთა", "პატარიძე",      TradeType.Carpenter,
                "ხისის ოსტატი 18 წლის გამოცდილებით. სამზარეულოს ავეყი, კარადები, კარები.",
                "1548449112-96a38a643324", 45m, true, 41.7100, 44.7500),
            ("ლია", "სურმანიძე",      TradeType.Carpenter,
                "თავისუფალი დიზაინის ხის ნაწარმოებები. ინდივიდუალური მიდგომა.",
                "1544723795-3fb6469f5b39", 40m, true, 41.7250, 44.7650),
            ("გოგი", "ჭანტურია",      TradeType.Carpenter,
                "კარების და კარადების მონტაჟი. პროფესიული ინსტრუმენტები.",
                "1564564321837-a57b7070ac4f", 35m, true, 41.7400, 44.8000),
            ("მაია", "დვალიშვილი", TradeType.Carpenter,
                "რესტავრაცია და რემონტი. ძველი ხის ნაწარმოები — კარები, ფანჯრები, ტერასები.",
                "1508214751196-bcfd4ca60f91", 50m, true, 41.6900, 44.8600),
            ("ბაჩო", "კვარაცხელია", TradeType.Carpenter,
                "ფანჟრების და კარების სპეციალისტი. დეტალური და ზუსტი ნამუშევრები.",
                "1540569014546-b89e6e98f1a2", 55m, true, 41.7150, 44.7850),
            ("ნათა", "ზარანდია",      TradeType.Carpenter,
                "ხის დამუშავება, კარის შეკეთება. მინიმალისტური სტილი.",
                "1488426862026-3ee34a7d66df", 30m, true, 41.7350, 44.7700),
            ("გელა", "მეტრეველი", TradeType.Carpenter,
                "ხის ოსტატი მესამე თაობის. სამზარეულო და სახლის ავეყი.",
                "1570295999919-56ceb5ecca61", 38m, false, 41.7200, 44.7950),

            // ── Finishers (8) ──
            ("ლაშა", "შენგელია",      TradeType.Finisher,
                "რემონტი და მოპირკეთება, ღებვა, შპაპლია, დეკორატიული სამუშაოები.",
                "1600486913747-55e5470d6f05", 30m, true, 41.7130, 44.7430),
            ("ვაკო", "კაკაბაძე",      TradeType.Finisher,
                "პროფესიული რემონტი 10 წლის გამოცდილებით. თანამედროვე დიზაინი.",
                "1506277886164-e25aa3f4ef7f", 35m, true, 41.7080, 44.7680),
            ("ილია", "ხუციშვილი", TradeType.Finisher,
                "კედლების მოპირკეთება, ფილების დაგება. თბილისის ყველა რაიონში.",
                "1507081323647-37f01a8ef7f4", 28m, true, 41.7300, 44.7870),
            ("სოფო", "თავბერიძე", TradeType.Finisher,
                "ღებვა და დეკორაცია. ტექსტურირებული კედლები, დეკორატიული ტიხრები.",
                "1531123897727-8f129e1688ce", 32m, true, 41.7450, 44.7550),
            ("ოთარ", "ჟაფარიძე",      TradeType.Finisher,
                "იატაკების მონტაჟი, ლამინატი, პარკეტი, ქვაბუ. ხარისხიანი და ხელმისაწვდომი ფასები.",
                "1583864697784-a0efc8379f70", 40m, true, 41.6920, 44.8000),
            ("მერაბ", "ლომიძე",            TradeType.Finisher,
                "შპაპლია, ღებვა, დეკორაცია. ვმუშაობ საბურთალოში და ვაკეში.",
                "1564564244660-5d73c057f2d2", 25m, true, 41.7000, 44.7750),
            ("ჟაბა", "ბერიძე",                  TradeType.Finisher,
                "თანამედროვე რემონტი, სავალე და საოფისე სივრცეები.",
                "1580518324671-c2f0833a3af3", 45m, true, 41.7180, 44.8050),
            ("ნინო", "კაპანაძე",      TradeType.Finisher,
                "მოპირკეთება და შპაპლია. 7 წლის გამოცდილება საცხოვრებელ ობიექტებზე.",
                "1567532939941-fe5f8e0e396c", 22m, false, 41.7350, 44.8200),

            // ── Handymen (7) ──
            ("რატი", "გოგიჩაიშვილი", TradeType.Handyman,
                "სახლის წვრილ-პატარა სამუშაოები. კედლების მონტაჟი, კარნიზები, შერემონტი.",
                "1504257432389-52343af06ae3", 20m, true, 41.7120, 44.7480),
            ("ელენე", "წულუკიძე", TradeType.Handyman,
                "ყველაფერი სახლის სამუშაო. ავეყის აწყობა, სურათების ჩამოკიდება.",
                "1489424731084-a5d8b219a5a0", 18m, true, 41.7300, 44.7600),
            ("ტატო", "ხარაიშვილი", TradeType.Handyman,
                "კარნიზები, ფარდები, თაროები. დროზე მოვალ, ხარისხიანი სამუშაო.",
                "1545167622-3a6ac756afa4", 22m, true, 41.7500, 44.7800),
            ("დარეჟანი", "ქავთარაძე", TradeType.Handyman,
                "გამოცდილი ხელოსანი 14 წელი. პატარა რემონტი და მოვლა.",
                "1558203728-00f45001cc67", 25m, true, 41.6950, 44.8150),
            ("ნიკა", "დარჩია",                  TradeType.Handyman,
                "ელექტრო ინსტრუმენტების შეკეთება. სახლის პატარა სამუშაოები.",
                "1506794778202-cad84cf45f1d", 30m, true, 41.7400, 44.7950),
            ("თეა", "ბერუაშვილი", TradeType.Handyman,
                "სახლის მოვლა და მოწესრიგება. დროზე მოვალ, ყურადღებით.",
                "1487412720507-e7ab37603c6f", 15m, true, 41.7280, 44.8080),
            ("სანდრო", "პატარიძე", TradeType.Handyman,
                "ყველაფერი სახლის პატარა სამუშაო. მომსახურება ვაკეში და საბურთალოში.",
                "1500648767791-00dcc994a43e", 28m, false, 41.7050, 44.8250),

            // ── HVAC (6) ──
            ("ვახთანგი", "გელაშვილი", TradeType.HVAC,
                "კონდიციონერების მონტაჟი და მომსახურება. სერტიფიცირებული ოსტატი.",
                "1560250097-0b93528c311a", 50m, true, 41.7160, 44.7470),
            ("ანა", "ზარანდია",            TradeType.HVAC,
                "გათბობის და გაგრილების სისთემები. 10 წლის გამოცდილება თბილისში.",
                "1573496359142-b8d87734a5a2", 45m, true, 41.7090, 44.7720),
            ("ლევანი", "ძნელაძე", TradeType.HVAC,
                "ვენტილაცია, გათბობა, კონდიციონერები. საგარანტიო მომსახურება ყველა ბრენდზე.",
                "1519085360753-af0119f7cbe7", 55m, true, 41.7320, 44.7820),
            ("გიგა", "ჩხეიძე",                  TradeType.HVAC,
                "სპლიტ-სისტემები და ინვერტორული კონდიციონერები. ენერგოეფექტურობა.",
                "1566492031773-4f4e44671857", 60m, true, 41.7450, 44.7600),
            ("ირაკლი", "მელაძე",      TradeType.HVAC,
                "კონდიციონერების და გათბობის სისთემების მონტაჟი. მოვიდა დროზე.",
                "1552058544-f2b08422138a", 40m, true, 41.6880, 44.8050),
            ("თამარ", "კობახიძე", TradeType.HVAC,
                "გათბობის სისთემების სპეციალისტი. საბიუჟეტო ფასები და მაღალი ხარისხი.",
                "1531746020798-e6953c6d8e04", 70m, false, 41.7200, 44.7900),

            // ── DrainCleaning (6) ──
            ("ბექა", "წიკლაური",      TradeType.DrainCleaning,
                "წყალგაყვანილობის სპეციალისტი. გადაუდებელი სერვისი 24/7.",
                "1540569014546-b89e6e98f1a2", 25m, true, 41.7130, 44.7500),
            ("მანანა", "ბაქრაძე", TradeType.DrainCleaning,
                "კანალიზაციის გაწმენდა. თბილისის ყველა რაიონში ვმუშაობ.",
                "1567532939941-fe5f8e0e396c", 22m, true, 41.7250, 44.7700),
            ("ჟაბა", "ნადირაძე",      TradeType.DrainCleaning,
                "საკანალიზაციო სამუშაოები და გაწმენდა. გამდინარეობა და გაჟონვა.",
                "1507081323647-37f01a8ef7f4", 28m, true, 41.7380, 44.7880),
            ("კახა", "შენგელია",      TradeType.DrainCleaning,
                "წყალგაყვანილობა და საკანალიზაციო სამუშაოები. დროზე მოვალ.",
                "1583864697784-a0efc8379f70", 30m, true, 41.6950, 44.8100),
            ("ლევანი", "პატარიძე", TradeType.DrainCleaning,
                "პროფესიული აღჭურვილობა და წყალგაყვანილობა. თბილისის ყველა რაიონში.",
                "1564564244660-5d73c057f2d2", 35m, true, 41.7100, 44.8200),
            ("შოთა", "დვალიშვილი", TradeType.DrainCleaning,
                "ვიდეოინსპექცია და გაწმენდა. გამოცდილი ოსტატი 9 წლის გამოცდილებით.",
                "1580518324671-c2f0833a3af3", 20m, false, 41.7450, 44.8150),
        };

        return raw.Select((c, i) => new CraftsmanSeed(
            c.First, c.Last, c.Trade, c.Bio,
            Portrait(c.PhotoId),
            PickPortfolio(c.Trade, i),
            c.Rate, c.Avail, c.Lat, c.Lng
        )).ToArray();
    }

    // ── Review comments in Georgian ─────────────────────────────────────

    private static readonly string[] PositiveComments =
    [
        "კარგი ოსტატია, დროზე მოვიდა და ხარისხიანად გააკეთა.",
        // კარგი ოსტატია, დროზე მოვიდა და ხარისხიანად გააკეთა.
        "ხარისხიანი სამუშაო, გირჩევნით.",
        // ხარისხიანი სამუშაო, გირჩევნით.
        "ძალიან კმაყოფილი ვარ შედეგით.",
        // ძალიან კმაყოფილი ვარ შედეგით.
        "პროფესიონალი მიდგომა, რეკომენდაციას ვიმსახურებს.",
        // პროფესიონალი მიდგომა, რეკომენდაციას ვიმსახურებს.
        "შესანიშნავი სამუშაო. აუცილებლად დავუკავშირდები.",
        // შესანიშნავი სამუშაო. აუცილებლად დავუკავშირდები.
        "დროზე მოვიდა, სწრაფად გააკეთა. მადლობა.",
        // დროზე მოვიდა, სწრაფად გააკეთა. მადლობა.
        "გამოცდილი ოსტატი, კარგად იცის საქმე. გირჩევთ.",
        // გამოცდილი ოსტატი, კარგად იცის საქმე. გირჩევთ.
        "სუფთა ყველაფერი, ფასი ხელმისაწვდომი.",
        // სუფთა ყველაფერი, ფასი ხელმისაწვდომი.
        "მადლობა კარგი სამუშაოსთვის. აუცილებლად ვურჩევ სხვებსაც.",
        // მადლობა კარგი სამუშაოსთვის. აუცილებლად ვურჩევ სხვებსაც.
        "შედეგი ბრწყინვალებია. მეორეჟერაც აუცილებლად მივმართავ.",
        // შედეგი ბრწყინვალებია. მეორეჯერაც აუცილებლად მივმართავ.
        "მიხარია რომ ასეთი ოსტატი გვყავს. პუნქტუალური და პასუხისმგებლო.",
        // მიხარია რომ ასეთი ოსტატი გვყავს. პუნქტუალური და პასუხისმგებლო.
        "ყველაფერი დეტალურად ახსნა და გადამილახა.",
        // ყველაფერი დეტალურად ახსნა და გადამილახა.
        "ძალიან კარგი ადამიანია, სასიამოვნოდ ექცევა.",
        // ძალიან კარგი ადამიანია, სასიამოვნოდ ექცევა.
        "სწრაფად და ხარისხიანად გააკეთა, რაც უნდა გაეკეთებინა.",
        // სწრაფად და ხარისხიანად გააკეთა, რაც უნდა გაეკეთებინა.
    ];

    private static readonly string[] NeutralComments =
    [
        "ნორმალური სამუშაო, მაგრამ დაგვიანესა.",
        // ნორმალური სამუშაო, მაგრამ დაგვიანესა.
        "სამუშაო შესრულდა, პატარა რამე გამოსასწორებელი რამე შეიძლებოდა.",
        // სამუშაო შესრულდა, პატარა რამე გამოსასწორებელი რამე შეიძლებოდა.
        "კარგია, მაგრამ დროში ვერ მოეტია.",
        // კარგია, მაგრამ დროში ვერ მოეტია.
        "სამუშაო დასრულდა. ფასი ცოტა მაღალი იყო.",
        // სამუშაო დასრულდა. ფასი ცოტა მაღალი იყო.
        "მისაღებია, მაგრამ უკეთესი რამე შეიძლებოდა.",
        // მისაღებია, მაგრამ უკეთესი რამე შეიძლებოდა.
        "დამაკმაყოფილებელი შედეგი, მაგრამ კომუნიკაცია შეიძლებოდა უკეთესი.",
        // დამაკმაყოფილებელი შედეგი, მაგრამ კომუნიკაცია შეიძლებოდა უკეთესი.
    ];

    private static readonly string[] BookingDescriptions =
    [
        "სააბაზანო რემონტი",
        "სამზარეულოს შეკეთება",
        "განათების მონტაჟი",
        "სააბაზანო სამუშაოები",
        "ელექტრო სამუშაოები",
        "წყალგაყვანილობის გაწმენდა",
        "კონდიციონერის მონტაჟი",
        "კედლების მოპირკეთება",
        "კარების შეკეთება",
        "ფანჟრის დამონტაჟება",
    ];
}
