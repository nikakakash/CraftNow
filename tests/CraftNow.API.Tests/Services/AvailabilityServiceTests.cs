using CraftNow.API.Models.DTOs.Scheduling;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;
using FluentAssertions;

namespace CraftNow.API.Tests.Services;

public class AvailabilityServiceTests
{
    [Fact]
    public async Task SetSlotsAsync_ReplacesExisting()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new AvailabilityService(db);
        await sut.SetSlotsAsync(craftsman.Id, new SetAvailabilityRequest
        {
            Slots = [new AvailabilitySlotInput { DayOfWeek = 1, StartMinutes = 540, EndMinutes = 1020 }]
        });
        await sut.SetSlotsAsync(craftsman.Id, new SetAvailabilityRequest
        {
            Slots = [new AvailabilitySlotInput { DayOfWeek = 2, StartMinutes = 600, EndMinutes = 900 }]
        });

        var slots = await sut.GetSlotsAsync(craftsman.Id);
        slots.Should().HaveCount(1);
        slots[0].DayOfWeek.Should().Be(2);
    }

    [Fact]
    public async Task SetSlotsAsync_RejectsInvertedInterval()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new AvailabilityService(db);
        var act = () => sut.SetSlotsAsync(craftsman.Id, new SetAvailabilityRequest
        {
            Slots = [new AvailabilitySlotInput { DayOfWeek = 1, StartMinutes = 900, EndMinutes = 600 }]
        });
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task IsAvailableAsync_NoSlotsConfigured_ReturnsTrue()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new AvailabilityService(db);
        var ok = await sut.IsAvailableAsync(craftsman.Id, DateTime.UtcNow.AddDays(1), TimeSpan.FromHours(1));
        ok.Should().BeTrue();
    }

    [Fact]
    public async Task IsAvailableAsync_BlockedByTimeOff_ReturnsFalse()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = new AvailabilityService(db);
        await sut.CreateTimeOffAsync(craftsman.Id, new CreateTimeOffRequest
        {
            StartsAt = DateTime.UtcNow.AddDays(1),
            EndsAt = DateTime.UtcNow.AddDays(3),
            Reason = "vacation"
        });

        var ok = await sut.IsAvailableAsync(craftsman.Id, DateTime.UtcNow.AddDays(1).AddHours(5), TimeSpan.FromHours(1));
        ok.Should().BeFalse();
    }
}
