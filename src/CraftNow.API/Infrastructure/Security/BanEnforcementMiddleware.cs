using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using CraftNow.API.Data;

namespace CraftNow.API.Infrastructure.Security;

/// <summary>
/// Blocks requests carrying a valid JWT that belongs to a user who has been banned or soft-deleted
/// *after* the token was issued. Without this, a 15-minute JWT still authorises a banned account
/// until it expires. Results are cached per-user for a short window to avoid hammering the DB.
/// </summary>
public class BanEnforcementMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);

    public BanEnforcementMiddleware(RequestDelegate next, IMemoryCache cache)
    {
        _next = next;
        _cache = cache;
    }

    public async Task Invoke(HttpContext context, ApplicationDbContext db)
    {
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var idClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(idClaim, out var userId))
            {
                var blocked = await IsBlockedAsync(db, userId);
                if (blocked)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync(
                        "{\"error\":\"Your account has been suspended.\"}");
                    return;
                }
            }
        }

        await _next(context);
    }

    private async Task<bool> IsBlockedAsync(ApplicationDbContext db, Guid userId)
    {
        var cacheKey = $"user:blocked:{userId}";
        if (_cache.TryGetValue<bool>(cacheKey, out var cached))
            return cached;

        // IgnoreQueryFilters so soft-deleted users are visible here (otherwise they'd appear "missing").
        var flags = await db.Users
            .IgnoreQueryFilters()
            .Where(u => u.Id == userId)
            .Select(u => new { u.IsBanned, u.IsDeleted })
            .FirstOrDefaultAsync();

        var blocked = flags is null || flags.IsBanned || flags.IsDeleted;
        _cache.Set(cacheKey, blocked, CacheTtl);
        return blocked;
    }

    /// <summary>Invalidate the cache entry (call after admin bans/deletes a user).</summary>
    public static void InvalidateUser(IMemoryCache cache, Guid userId)
        => cache.Remove($"user:blocked:{userId}");
}
