using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Scheduling;
using CraftNow.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _db;

    public AvailabilityService(ApplicationDbContext db) => _db = db;

    public async Task<List<AvailabilitySlotDto>> GetSlotsAsync(Guid craftsmanId, CancellationToken ct = default)
    {
        var slots = await _db.CraftsmanAvailabilities
            .AsNoTracking()
            .Where(s => s.CraftsmanId == craftsmanId)
            .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartMinutes)
            .ToListAsync(ct);
        return slots.Select(s => new AvailabilitySlotDto
        {
            Id = s.Id,
            DayOfWeek = s.DayOfWeek,
            StartMinutes = s.StartMinutes,
            EndMinutes = s.EndMinutes,
        }).ToList();
    }

    public async Task SetSlotsAsync(Guid craftsmanId, SetAvailabilityRequest request, CancellationToken ct = default)
    {
        foreach (var s in request.Slots)
        {
            if (s.EndMinutes <= s.StartMinutes)
                throw new InvalidOperationException("End time must be after start time.");
        }

        var existing = await _db.CraftsmanAvailabilities
            .Where(s => s.CraftsmanId == craftsmanId)
            .ToListAsync(ct);
        _db.CraftsmanAvailabilities.RemoveRange(existing);

        foreach (var s in request.Slots)
        {
            _db.CraftsmanAvailabilities.Add(new CraftsmanAvailability
            {
                CraftsmanId = craftsmanId,
                DayOfWeek = s.DayOfWeek,
                StartMinutes = s.StartMinutes,
                EndMinutes = s.EndMinutes,
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<TimeOffDto>> GetTimeOffAsync(Guid craftsmanId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.CraftsmanTimeOffs
            .AsNoTracking()
            .Where(t => t.CraftsmanId == craftsmanId && t.EndsAt >= now.AddDays(-7))
            .OrderBy(t => t.StartsAt)
            .ToListAsync(ct);
        return rows.Select(t => new TimeOffDto
        {
            Id = t.Id,
            StartsAt = t.StartsAt,
            EndsAt = t.EndsAt,
            Reason = t.Reason,
        }).ToList();
    }

    public async Task<TimeOffDto> CreateTimeOffAsync(Guid craftsmanId, CreateTimeOffRequest request, CancellationToken ct = default)
    {
        if (request.EndsAt <= request.StartsAt)
            throw new InvalidOperationException("End time must be after start time.");

        var row = new CraftsmanTimeOff
        {
            CraftsmanId = craftsmanId,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            Reason = request.Reason,
        };
        _db.CraftsmanTimeOffs.Add(row);
        await _db.SaveChangesAsync(ct);

        return new TimeOffDto { Id = row.Id, StartsAt = row.StartsAt, EndsAt = row.EndsAt, Reason = row.Reason };
    }

    public async Task DeleteTimeOffAsync(Guid craftsmanId, Guid timeOffId, CancellationToken ct = default)
    {
        var row = await _db.CraftsmanTimeOffs
            .FirstOrDefaultAsync(t => t.Id == timeOffId && t.CraftsmanId == craftsmanId, ct);
        if (row is null) return;
        _db.CraftsmanTimeOffs.Remove(row);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsAvailableAsync(Guid craftsmanId, DateTime startUtc, TimeSpan duration, CancellationToken ct = default)
    {
        var end = startUtc + duration;

        var blocked = await _db.CraftsmanTimeOffs
            .AnyAsync(t => t.CraftsmanId == craftsmanId && t.StartsAt < end && t.EndsAt > startUtc, ct);
        if (blocked) return false;

        var slots = await _db.CraftsmanAvailabilities
            .Where(s => s.CraftsmanId == craftsmanId)
            .ToListAsync(ct);
        if (slots.Count == 0) return true;

        var dow = (int)startUtc.DayOfWeek;
        var startMin = startUtc.Hour * 60 + startUtc.Minute;
        var endMin = end.Hour * 60 + end.Minute;
        if (end.Date != startUtc.Date) endMin = 1440;

        return slots.Any(s => s.DayOfWeek == dow && s.StartMinutes <= startMin && s.EndMinutes >= endMin);
    }
}
