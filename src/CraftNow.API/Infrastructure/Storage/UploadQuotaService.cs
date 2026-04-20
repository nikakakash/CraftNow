using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;

namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Per-user daily upload quota. Backed by <see cref="IMemoryCache"/>; resets 24h after first upload of the day.
/// Good enough while the app runs on a single instance. When scaling out, back this with Redis or a DB table
/// (see <c>TODO(scale)</c> below).
/// </summary>
public sealed class UploadQuotaService
{
    private readonly IMemoryCache _cache;
    public const int DailyLimit = 50;

    public UploadQuotaService(IMemoryCache cache) => _cache = cache;

    public bool TryReserve(ClaimsPrincipal user, out int remaining)
    {
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anon";
        var key = $"upload-quota:{userId}";

        // TODO(scale): replace with a persistent counter (Redis INCR with TTL, or per-user row in DB)
        // when we move beyond a single instance.
        var count = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            return 0;
        });

        if (count >= DailyLimit)
        {
            remaining = 0;
            return false;
        }

        _cache.Set(key, count + 1, TimeSpan.FromDays(1));
        remaining = DailyLimit - (count + 1);
        return true;
    }
}
