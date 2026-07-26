using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CraftNow.API.Infrastructure.Geocoding;

/// <summary>
/// Forward-geocoding via OpenStreetMap Nominatim. Free, no API key. Rate limit
/// is ~1 req/sec per their usage policy (https://operations.osmfoundation.org/policies/nominatim/),
/// which is fine for our traffic — geocoding happens only on job submission and
/// when a craftsman saves their service location.
/// <para>
/// Per Nominatim's policy we send a <c>User-Agent</c> identifying the application
/// and a contact email (<c>craftnowteam@gmail.com</c>) so their maintainers can
/// reach us before banning on abuse. Coordinates are cached forever on the owning
/// row (a geocoded address doesn't move), so we never re-query the same input.
/// </para>
/// <para>
/// Never throws. Network errors, parse errors, empty results — all return <c>null</c>.
/// The caller's workflow must tolerate a missing coord.
/// </para>
/// </summary>
public sealed class NominatimGeocoder : IGeocoder
{
    private const string SearchPath = "search?format=json&limit=1&q=";

    private readonly HttpClient _http;
    private readonly ILogger<NominatimGeocoder> _logger;

    public NominatimGeocoder(HttpClient http, ILogger<NominatimGeocoder> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<GeocodeResult?> GeocodeAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;

        var url = SearchPath + Uri.EscapeDataString(query.Trim());

        try
        {
            var results = await _http.GetFromJsonAsync<NominatimHit[]>(url, ct);
            if (results is null || results.Length == 0)
            {
                _logger.LogInformation("Geocode miss for {Query}", query);
                return null;
            }

            var hit = results[0];
            if (!double.TryParse(hit.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(hit.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            {
                _logger.LogWarning("Geocode returned unparseable lat/lon for {Query}: {Lat}/{Lon}", query, hit.Lat, hit.Lon);
                return null;
            }

            return new GeocodeResult(lat, lon);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(ex, "Geocode request failed for {Query}", query);
            return null;
        }
    }

    private sealed class NominatimHit
    {
        [JsonPropertyName("lat")] public string Lat { get; set; } = "";
        [JsonPropertyName("lon")] public string Lon { get; set; } = "";
    }
}
