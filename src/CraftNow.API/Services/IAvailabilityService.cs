using CraftNow.API.Models.DTOs.Scheduling;

namespace CraftNow.API.Services;

public interface IAvailabilityService
{
    Task<List<AvailabilitySlotDto>> GetSlotsAsync(Guid craftsmanId, CancellationToken ct = default);
    Task SetSlotsAsync(Guid craftsmanId, SetAvailabilityRequest request, CancellationToken ct = default);

    Task<List<TimeOffDto>> GetTimeOffAsync(Guid craftsmanId, CancellationToken ct = default);
    Task<TimeOffDto> CreateTimeOffAsync(Guid craftsmanId, CreateTimeOffRequest request, CancellationToken ct = default);
    Task DeleteTimeOffAsync(Guid craftsmanId, Guid timeOffId, CancellationToken ct = default);

    /// <summary>
    /// True if the craftsman can accept a booking starting at the given UTC timestamp and duration.
    /// Combines weekly availability with ad-hoc time-off windows.
    /// </summary>
    Task<bool> IsAvailableAsync(Guid craftsmanId, DateTime startUtc, TimeSpan duration, CancellationToken ct = default);
}
