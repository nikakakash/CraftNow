namespace CraftNow.API.Infrastructure.Geocoding;

/// <summary>
/// Forward-geocodes a free-text address (street + city / just city name) into
/// WGS-84 coordinates. Implementations MUST be best-effort and non-throwing:
/// a geocode failure returns <c>null</c> rather than raising, because callers
/// are mid-transaction and a missing coord is acceptable — the feature just
/// degrades gracefully (no distance badge).
/// </summary>
public interface IGeocoder
{
    Task<GeocodeResult?> GeocodeAsync(string query, CancellationToken ct = default);
}

public readonly record struct GeocodeResult(double Latitude, double Longitude);
