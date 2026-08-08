using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using CraftNow.API.Data;
using CraftNow.API.Infrastructure.Email;
using CraftNow.API.Infrastructure.Geocoding;
using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models.DTOs.Credits;
using CraftNow.API.Services;

namespace CraftNow.API.Tests.Helpers;

/// <summary>
/// Factory for no-op service doubles used when a unit test needs to construct a
/// real service under test but doesn't want to assert anything on its side-effect
/// collaborators (notifications, refresh tokens, email). Prefer these over <c>null!</c>;
/// they keep Moq call-counting available and make the test's intent explicit.
/// </summary>
internal static class TestDoubles
{
    public static INotificationService NoOpNotifications() => Mock.Of<INotificationService>();

    public static IRefreshTokenService NoOpRefreshTokens()
    {
        var mock = new Mock<IRefreshTokenService>();
        // IssueAsync's return value is dereferenced by AuthService — a null default would
        // NRE. Hand back a throwaway token so the happy path in tests keeps running.
        mock.Setup(x => x.IssueAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IssuedRefreshToken("test-refresh-token", DateTime.UtcNow.AddDays(7)));
        return mock.Object;
    }

    public static IEmailSender NoOpEmail() => Mock.Of<IEmailSender>();

    /// <summary>
    /// Geocoder that always returns null (simulating "address couldn't be resolved").
    /// Use <see cref="FixedGeocoder"/> when a test needs deterministic coords.
    /// </summary>
    public static IGeocoder NoOpGeocoder() => Mock.Of<IGeocoder>();

    /// <summary>
    /// Credit service that returns sensible defaults. By default, all jobs are
    /// considered unlocked (IsJobUnlockedAsync → true) so existing pre-credit tests
    /// continue to work. Tests for the credit gate override this behavior.
    /// </summary>
    public static ICreditService NoOpCreditService(bool allUnlocked = true)
    {
        var mock = new Mock<ICreditService>();
        mock.Setup(x => x.IsFreeStage).Returns(allUnlocked);
        mock.Setup(x => x.BaseAcceptCost).Returns(2);
        mock.Setup(x => x.MaxAcceptCost).Returns(6);
        mock.Setup(x => x.IsJobUnlockedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(allUnlocked);
        mock.Setup(x => x.GetUnlockedJobIdsAsync(It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid craftsmanId, IEnumerable<Guid> jobIds, CancellationToken _) =>
                allUnlocked ? jobIds.ToList() : new List<Guid>());
        mock.Setup(x => x.CalculateUnlockCost(It.IsAny<decimal?>()))
            .Returns(2);
        mock.Setup(x => x.GrantSignupCreditsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreditBalanceDto { Balance = 10 });
        mock.Setup(x => x.ChargeOfferAcceptAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(6);
        mock.Setup(x => x.ChargeBookingAcceptAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(6);
        return mock.Object;
    }

    /// <summary>
    /// IConfiguration carrying the offer-model knobs the services read at construction.
    /// Defaults mirror appsettings: FreeStage off, 10 signup coins, 5 applicants.
    /// Accept cost is deliberately absent — it is derived from the budget tiers in
    /// <c>CreditService.CalculateUnlockCost</c>, not configurable.
    /// </summary>
    public static IConfiguration TestConfig(
        bool freeStage = false, int initialGrant = 10, int maxApplicants = 5) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Credits:FreeStage"] = freeStage.ToString(),
                ["Credits:InitialGrant"] = initialGrant.ToString(),
                ["JobRequests:MaxApplicants"] = maxApplicants.ToString(),
            })
            .Build();

    /// <summary>
    /// A REAL CreditService over the given DbContext — use when a test needs actual
    /// coin balances / charges (offer-accept, signup grant) rather than mocked defaults.
    /// </summary>
    public static ICreditService RealCreditService(ApplicationDbContext db, IConfiguration? config = null) =>
        new CreditService(db, new NoOpPaymentGateway(), NoOpNotifications(), NullLogger<CreditService>.Instance, config ?? TestConfig());

    /// <summary>
    /// Geocoder that returns a fixed coord for any non-empty query. Makes distance /
    /// coord-population assertions deterministic without touching the real network.
    /// </summary>
    public sealed class FixedGeocoder : IGeocoder
    {
        private readonly GeocodeResult? _result;
        public FixedGeocoder(double lat, double lng) => _result = new GeocodeResult(lat, lng);
        public FixedGeocoder() => _result = null;
        public Task<GeocodeResult?> GeocodeAsync(string query, CancellationToken ct = default)
            => Task.FromResult(string.IsNullOrWhiteSpace(query) ? null : _result);
    }
}
