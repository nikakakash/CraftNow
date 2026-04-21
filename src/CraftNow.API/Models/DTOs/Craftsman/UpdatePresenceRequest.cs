using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Models.DTOs.Craftsman;

/// <summary>
/// Heartbeat body posted by the craftsman's browser every ~5 min while "Go online"
/// is active. Lat/lng come straight from <c>navigator.geolocation</c>; the server
/// trusts them (there's no way to cryptographically prove a browser's location).
/// Abuse mitigation is rate-limiting + the reputation system.
/// </summary>
public class UpdatePresenceRequest
{
    [Range(-90, 90)] public double Latitude { get; set; }
    [Range(-180, 180)] public double Longitude { get; set; }
}
