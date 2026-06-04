using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class FavoriteService : IFavoriteService
{
    private readonly ApplicationDbContext _db;

    public FavoriteService(ApplicationDbContext db) => _db = db;

    public async Task<bool> ToggleFavoriteAsync(Guid userId, Guid craftsmanId, CancellationToken ct = default)
    {
        var existing = await _db.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.CraftsmanId == craftsmanId, ct);

        if (existing is not null)
        {
            _db.Favorites.Remove(existing);
            await _db.SaveChangesAsync(ct);
            return false;
        }

        _db.Favorites.Add(new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CraftsmanId = craftsmanId
        });
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<CraftsmanProfileDto>> GetFavoritesAsync(Guid userId, CancellationToken ct = default)
    {
        var favoriteIds = await _db.Favorites
            .Where(f => f.UserId == userId)
            .Select(f => f.CraftsmanId)
            .ToListAsync(ct);

        if (favoriteIds.Count == 0) return [];

        var craftsmen = await _db.Users
            .AsNoTracking()
            .Where(u => favoriteIds.Contains(u.Id) && u.Role == UserRole.Craftsman)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.City,
                u.Trades,
                u.Bio,
                u.ProfilePhotoUrl,
                u.IsAvailable,
                u.AvailabilityNote,
                u.IsVerified,
                u.HourlyRate,
            })
            .ToListAsync(ct);

        // M8: single GROUP BY aggregate instead of one Reviews query per favorite.
        // Before: 2 + N queries for a user with N favorites. After: 3 queries flat.
        var aggregates = await _db.Reviews
            .AsNoTracking()
            .Where(r => favoriteIds.Contains(r.CraftsmanId))
            .GroupBy(r => r.CraftsmanId)
            .Select(g => new { CraftsmanId = g.Key, Avg = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToDictionaryAsync(a => a.CraftsmanId, ct);

        return craftsmen.Select(c =>
        {
            var agg = aggregates.GetValueOrDefault(c.Id);
            return new CraftsmanProfileDto
            {
                Id = c.Id,
                FullName = c.FullName,
                // Anti-bypass: contact info hidden — mirrors CraftsmanService.MapToDto().
                PhoneNumber = string.Empty,
                WhatsAppLink = string.Empty,
                City = c.City,
                Trades = c.Trades,
                Bio = c.Bio,
                ProfilePhotoUrl = c.ProfilePhotoUrl,
                IsAvailable = c.IsAvailable,
                AvailabilityNote = c.AvailabilityNote,
                AverageRating = agg?.Avg ?? 0,
                ReviewCount = agg?.Count ?? 0,
                IsVerified = c.IsVerified,
                HourlyRate = c.HourlyRate,
            };
        }).ToList();
    }

    public async Task<bool> IsFavoritedAsync(Guid userId, Guid craftsmanId, CancellationToken ct = default)
    {
        return await _db.Favorites
            .AnyAsync(f => f.UserId == userId && f.CraftsmanId == craftsmanId, ct);
    }
}
