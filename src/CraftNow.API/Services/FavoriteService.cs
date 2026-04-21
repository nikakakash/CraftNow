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

    public async Task<bool> ToggleFavoriteAsync(Guid userId, Guid craftsmanId)
    {
        var existing = await _db.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.CraftsmanId == craftsmanId);

        if (existing is not null)
        {
            _db.Favorites.Remove(existing);
            await _db.SaveChangesAsync();
            return false;
        }

        _db.Favorites.Add(new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CraftsmanId = craftsmanId
        });
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<CraftsmanProfileDto>> GetFavoritesAsync(Guid userId)
    {
        var favoriteIds = await _db.Favorites
            .Where(f => f.UserId == userId)
            .Select(f => f.CraftsmanId)
            .ToListAsync();

        var craftsmen = await _db.Users
            .Where(u => favoriteIds.Contains(u.Id) && u.Role == UserRole.Craftsman)
            .ToListAsync();

        var result = new List<CraftsmanProfileDto>();
        foreach (var c in craftsmen)
        {
            var reviews = await _db.Reviews.Where(r => r.CraftsmanId == c.Id).ToListAsync();
            result.Add(new CraftsmanProfileDto
            {
                Id = c.Id,
                FullName = c.FullName,
                PhoneNumber = c.PhoneNumber ?? "",
                WhatsAppLink = c.WhatsAppLink,
                City = c.City,
                Trades = c.Trades,
                Bio = c.Bio,
                ProfilePhotoUrl = c.ProfilePhotoUrl,
                IsAvailable = c.IsAvailable,
                AvailabilityNote = c.AvailabilityNote,
                AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0,
                ReviewCount = reviews.Count,
                IsVerified = c.IsVerified,
                HourlyRate = c.HourlyRate,
            });
        }

        return result;
    }

    public async Task<bool> IsFavoritedAsync(Guid userId, Guid craftsmanId)
    {
        return await _db.Favorites
            .AnyAsync(f => f.UserId == userId && f.CraftsmanId == craftsmanId);
    }
}
