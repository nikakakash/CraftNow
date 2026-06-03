using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class JobRequestServiceGeocodingTests
{
    [Fact]
    public async Task CreateJobRequestAsync_SuccessfulGeocode_PersistsCoords()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        // FixedGeocoder mimics a successful Nominatim hit on Tbilisi center.
        var geocoder = new TestDoubles.FixedGeocoder(41.7151, 44.8271);
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), geocoder, TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var result = await sut.CreateJobRequestAsync(customer.Id, new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix leak",
            Address = "Chavchavadze 12",
            Urgency = UrgencyLevel.Flexible,
        });

        result.Latitude.Should().BeApproximately(41.7151, 0.0001);
        result.Longitude.Should().BeApproximately(44.8271, 0.0001);

        var saved = await db.JobRequests.FirstAsync(j => j.Id == result.Id);
        saved.Latitude.Should().BeApproximately(41.7151, 0.0001);
        saved.Longitude.Should().BeApproximately(44.8271, 0.0001);
    }

    [Fact]
    public async Task CreateJobRequestAsync_GeocodeFails_JobStillSavedWithNullCoords()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        // Geocoder that never resolves — the job must still save, without coords.
        var geocoder = new TestDoubles.FixedGeocoder();
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), geocoder, TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var result = await sut.CreateJobRequestAsync(customer.Id, new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Fix leak",
            Address = "Nonsense address that doesn't geocode",
            Urgency = UrgencyLevel.Flexible,
        });

        result.Should().NotBeNull();
        result.Latitude.Should().BeNull();
        result.Longitude.Should().BeNull();
    }

    [Fact]
    public async Task CreateJobRequestAsync_NoAddress_SkipsGeocode()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        // FixedGeocoder would return a coord if asked — but no Address means no call.
        var geocoder = new TestDoubles.FixedGeocoder(41.7, 44.8);
        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), geocoder, TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var result = await sut.CreateJobRequestAsync(customer.Id, new CreateJobRequestDto
        {
            TradeType = TradeType.Plumber,
            Description = "Remote advice only",
            Address = null,
            Urgency = UrgencyLevel.Flexible,
        });

        result.Latitude.Should().BeNull();
        result.Longitude.Should().BeNull();
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_WithViewerCoords_PopulatesDistance()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();

        // Seed one job already-geocoded in Vake.
        db.JobRequests.Add(new Models.Entities.JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Vake job",
            Status = JobRequestStatus.Open,
            Latitude = 41.709,
            Longitude = 44.769,
        });
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        // Viewer sits in Saburtalo — Haversine should give a small positive number.
        var page = await sut.GetOpenJobRequestsAsync(
            trade: null, search: null, page: 1, pageSize: 20,
            viewerLat: 41.729, viewerLng: 44.754);

        page.Items.Should().HaveCount(1);
        page.Items[0].DistanceKm.Should().NotBeNull();
        page.Items[0].DistanceKm!.Value.Should().BeInRange(0, 5);
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_WithoutViewerCoords_DistanceIsNull()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        db.JobRequests.Add(new Models.Entities.JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Any job",
            Status = JobRequestStatus.Open,
            Latitude = 41.709,
            Longitude = 44.769,
        });
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var page = await sut.GetOpenJobRequestsAsync(
            trade: null, search: null, page: 1, pageSize: 20,
            viewerLat: null, viewerLng: null);

        page.Items[0].DistanceKm.Should().BeNull();
    }

    [Fact]
    public async Task GetOpenJobRequestsAsync_JobMissingCoords_DistanceIsNullEvenWithViewer()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        db.JobRequests.Add(new Models.Entities.JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Un-geocoded job",
            Status = JobRequestStatus.Open,
            Latitude = null,
            Longitude = null,
        });
        await db.SaveChangesAsync();

        var sut = new JobRequestService(db, TestDoubles.NoOpNotifications(), TestDoubles.NoOpGeocoder(), TestDoubles.NoOpCreditService(), TestDoubles.TestConfig());

        var page = await sut.GetOpenJobRequestsAsync(
            trade: null, search: null, page: 1, pageSize: 20,
            viewerLat: 41.729, viewerLng: 44.754);

        page.Items[0].DistanceKm.Should().BeNull();
    }
}
