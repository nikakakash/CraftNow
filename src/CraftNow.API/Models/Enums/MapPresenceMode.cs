namespace CraftNow.API.Models.Enums;

/// <summary>
/// Craftsman's opt-in choice for map visibility. Drives the composite query
/// in <c>CraftsmanService.GetMapPinsAsync</c> and the client-side "Go online"
/// toggle.
/// </summary>
public enum MapPresenceMode
{
    /// <summary>Not shown on the public map. Default.</summary>
    Off = 0,

    /// <summary>Pin at <c>ServiceLatitude/Longitude</c> — always visible while opted in.
    /// Intended for craftsmen with a fixed workshop / shop front.</summary>
    Static = 1,

    /// <summary>Pin at <c>CurrentLatitude/Longitude</c> while <c>OnlineUntil &gt; now</c>.
    /// Coord is refreshed by the browser every ~5 min via the presence endpoint.</summary>
    Live = 2,
}
