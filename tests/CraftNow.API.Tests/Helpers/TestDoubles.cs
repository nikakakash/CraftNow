using Moq;
using CraftNow.API.Infrastructure.Email;
using CraftNow.API.Infrastructure.Geocoding;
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
        mock.Setup(x => x.IssueAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string?>()))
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
