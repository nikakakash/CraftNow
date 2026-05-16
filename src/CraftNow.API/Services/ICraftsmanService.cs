using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface ICraftsmanService
{
    Task<PaginatedResponse<CraftsmanProfileDto>> GetCraftsmenAsync(TradeType? trade = null, string? search = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Every craftsman currently visible on the public discovery map — either
    /// Static (workshop pin) or Live (GPS pin with unexpired TTL). Coords are
    /// jittered to ~250m by the service before return. Unpaginated; the map
    /// renders all pins in one pass. Excludes banned and soft-deleted users.
    /// </summary>
    Task<List<CraftsmanMapPinDto>> GetMapPinsAsync(
        TradeType? trade = null,
        bool verifiedOnly = false,
        bool availableOnly = false,
        CancellationToken ct = default);

    /// <summary>
    /// Presence result codes. Maps to controller HTTP status in the usual way.
    /// </summary>
    public enum PresenceUpdateResult
    {
        Success,
        NotFound,
        NotLiveMode, // craftsman exists but MapPresenceMode != Live
    }

    /// <summary>
    /// Records a live-presence heartbeat. Sets <c>CurrentLatitude/Longitude</c>
    /// and bumps <c>OnlineUntil</c> by 15 min. Rejects with <c>NotLiveMode</c>
    /// when the craftsman isn't in Live mode — prevents stale clients (or
    /// attackers with a leaked token) from leaking a coord after mode-change.
    /// </summary>
    Task<PresenceUpdateResult> UpdatePresenceAsync(
        Guid craftsmanId,
        double latitude,
        double longitude,
        CancellationToken ct = default);

    /// <summary>Clears <c>OnlineUntil</c>. Idempotent. <c>NotFound</c> if user doesn't exist.</summary>
    Task<PresenceUpdateResult> GoOfflineAsync(
        Guid craftsmanId,
        CancellationToken ct = default);
}
