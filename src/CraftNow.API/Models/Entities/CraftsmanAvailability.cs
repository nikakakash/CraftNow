namespace CraftNow.API.Models.Entities;

/// <summary>
/// Weekly recurring availability slot for a craftsman. The booking form uses
/// this to show only valid hours. Typed replacement for the legacy stringly-
/// typed <see cref="ApplicationUser.AvailabilityScheduleJson"/>.
/// </summary>
public class CraftsmanAvailability
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CraftsmanId { get; set; }
    public ApplicationUser? Craftsman { get; set; }

    /// <summary>0 = Sunday, 1 = Monday, ..., 6 = Saturday.</summary>
    public int DayOfWeek { get; set; }

    /// <summary>Minutes since midnight (e.g. 9:00 = 540).</summary>
    public int StartMinutes { get; set; }
    public int EndMinutes { get; set; }
}

/// <summary>
/// Ad-hoc blackout window (vacation, sick leave, holiday). Overrides the
/// weekly availability for the configured interval.
/// </summary>
public class CraftsmanTimeOff
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CraftsmanId { get; set; }
    public ApplicationUser? Craftsman { get; set; }

    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    public string? Reason { get; set; }
}
