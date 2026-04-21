namespace CraftNow.API.Infrastructure.Geocoding;

/// <summary>
/// Snaps a lat/lng coordinate to a coarse grid so the public map endpoint
/// doesn't leak a craftsman's exact address. The grid size is ~250m at
/// Tbilisi's latitude — precise enough to be useful as a discovery map,
/// imprecise enough to not identify a specific house.
/// <para>
/// Deterministic: the same input always produces the same output, so a pin
/// doesn't jump between requests. No hashing, no secret key — just grid snap.
/// </para>
/// </summary>
public static class MapCoordJitter
{
    // 0.00225° of latitude ≈ 250m. At ~42°N longitude is shorter per degree
    // (cos(42°) ≈ 0.74) so the cell is ~185m E-W — still inside the "privacy
    // bucket" we want; precision asymmetry is acceptable for a visual map.
    private const double CellSizeDeg = 0.00225;

    public static (double Lat, double Lng) Round(double lat, double lng) =>
    (
        Math.Round(lat / CellSizeDeg) * CellSizeDeg,
        Math.Round(lng / CellSizeDeg) * CellSizeDeg
    );
}
