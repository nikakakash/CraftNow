using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Scheduling;

public class AvailabilitySlotDto
{
    public Guid Id { get; set; }
    public int DayOfWeek { get; set; }
    public int StartMinutes { get; set; }
    public int EndMinutes { get; set; }
}

public class SetAvailabilityRequest
{
    [Required, MaxLength(50)]
    public List<AvailabilitySlotInput> Slots { get; set; } = [];
}

public class AvailabilitySlotInput
{
    [Range(0, 6)]
    public int DayOfWeek { get; set; }

    [Range(0, 1440)]
    public int StartMinutes { get; set; }

    [Range(0, 1440)]
    public int EndMinutes { get; set; }
}

public class TimeOffDto
{
    public Guid Id { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Reason { get; set; }
}

public class CreateTimeOffRequest
{
    [Required] public DateTime StartsAt { get; set; }
    [Required] public DateTime EndsAt { get; set; }
    [MaxLength(200)] public string? Reason { get; set; }
}
