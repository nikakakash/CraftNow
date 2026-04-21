using CraftNow.API.Models.Enums;

namespace CraftNow.API.Models.DTOs.Craftsman;

/// <summary>
/// Minimal shape for a single pin on the craftsmen discovery map. Kept lean
/// because one request renders every visible craftsman — an expanded
/// <see cref="CraftsmanProfileDto"/> per pin would waste bandwidth and
/// leak fields the map doesn't use (bio, portfolio URLs, schedule JSON).
/// </summary>
public class CraftsmanMapPinDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public List<TradeType> Trades { get; set; } = [];
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool IsVerified { get; set; }
    public bool IsAvailable { get; set; }

    /// <summary>Jittered to ~250m via <c>MapCoordJitter.Round</c>. Not the raw coord.</summary>
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>"static" when derived from <c>ServiceLatitude/Longitude</c>, "live" from <c>CurrentLatitude/Longitude</c>.</summary>
    public string PinType { get; set; } = "static";
}
