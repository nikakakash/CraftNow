using FluentAssertions;
using CraftNow.API.Infrastructure.Geocoding;

namespace CraftNow.API.Tests.Infrastructure;

public class MapCoordJitterTests
{
    [Fact]
    public void Round_IsDeterministic()
    {
        var a = MapCoordJitter.Round(41.7151, 44.8271);
        var b = MapCoordJitter.Round(41.7151, 44.8271);
        a.Should().Be(b);
    }

    [Fact]
    public void Round_CollapsesCloseCoordsToSameCell()
    {
        // Two points <100m apart — should snap to the same grid cell.
        var a = MapCoordJitter.Round(41.7151, 44.8271);
        var b = MapCoordJitter.Round(41.7152, 44.8272);
        a.Should().Be(b);
    }

    [Fact]
    public void Round_FarPointsLandInDifferentCells()
    {
        // ~500m apart — must land in different cells.
        var a = MapCoordJitter.Round(41.7151, 44.8271);
        var b = MapCoordJitter.Round(41.7200, 44.8321);
        a.Should().NotBe(b);
    }

    [Fact]
    public void Round_OutputStaysWithin300MetersOfInput()
    {
        // The snap is at most ~half a cell away. 250m cells → <200m at worst.
        // Crude assertion: the distance from input to snapped output is never
        // more than ~300m (give some slack for the lat/lng asymmetry at 42°N).
        var (jLat, jLng) = MapCoordJitter.Round(41.7184, 44.8025);
        var dist = Haversine.DistanceKm(41.7184, 44.8025, jLat, jLng);
        dist.Should().BeLessThan(0.3); // 300m
    }
}
