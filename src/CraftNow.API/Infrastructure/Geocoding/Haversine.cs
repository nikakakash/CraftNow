namespace CraftNow.API.Infrastructure.Geocoding;

/// <summary>
/// Great-circle distance on a sphere. Earth isn't quite a sphere so the error
/// is &lt;0.5% — more than accurate enough for "how far is this job from this
/// craftsman's base". For precise routing you'd want OSRM / Valhalla; for a
/// "3.2 km away" badge this is the cheapest correct answer.
/// </summary>
public static class Haversine
{
    private const double EarthRadiusKm = 6371.0;

    public static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = DegToRad(lat2 - lat1);
        var dLng = DegToRad(lng2 - lng1);
        var sinDLatHalf = Math.Sin(dLat / 2);
        var sinDLngHalf = Math.Sin(dLng / 2);

        var a = sinDLatHalf * sinDLatHalf
              + Math.Cos(DegToRad(lat1)) * Math.Cos(DegToRad(lat2))
              * sinDLngHalf * sinDLngHalf;
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    private static double DegToRad(double deg) => deg * Math.PI / 180.0;
}
