using FluentAssertions;
using CraftNow.API.Infrastructure.Geocoding;

namespace CraftNow.API.Tests.Infrastructure;

public class HaversineTests
{
    [Fact]
    public void DistanceKm_SamePoint_ReturnsZero()
    {
        Haversine.DistanceKm(41.7151, 44.8271, 41.7151, 44.8271)
            .Should().BeApproximately(0, 0.001);
    }

    [Fact]
    public void DistanceKm_TbilisiToBatumi_IsAboutTwoSeventyKm()
    {
        // Great-circle (as-the-crow-flies) distance between Tbilisi and Batumi is ~265 km.
        // The driving route is longer (~370 km) because the road wraps the Lesser Caucasus —
        // we're not modeling that here.
        var d = Haversine.DistanceKm(41.7151, 44.8271, 41.6168, 41.6367);
        d.Should().BeInRange(255, 280);
    }

    [Fact]
    public void DistanceKm_VakeToSaburtalo_IsUnderFiveKm()
    {
        // Two inner-Tbilisi neighborhoods — Vake (~41.709, 44.769) to Saburtalo (~41.729, 44.754).
        var d = Haversine.DistanceKm(41.709, 44.769, 41.729, 44.754);
        d.Should().BeLessThan(5);
    }

    [Fact]
    public void DistanceKm_IsSymmetric()
    {
        var a = Haversine.DistanceKm(41.7, 44.8, 41.6, 41.6);
        var b = Haversine.DistanceKm(41.6, 41.6, 41.7, 44.8);
        a.Should().BeApproximately(b, 0.0001);
    }
}
