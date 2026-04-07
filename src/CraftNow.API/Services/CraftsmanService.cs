using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class CraftsmanService : ICraftsmanService
{
    private readonly ApplicationDbContext _db;

    public CraftsmanService(ApplicationDbContext db) => _db = db;

    public async Task<List<CraftsmanProfileDto>> GetCraftsmenAsync(TradeType? trade = null)
    {
        var query = _db.Users.Where(u => u.Role == UserRole.Craftsman);

        if (trade.HasValue)
            query = query.Where(u => u.Trades.Contains(trade.Value));

        var craftsmen = await query.ToListAsync();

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
                AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0,
                ReviewCount = reviews.Count
            });
        }

        return result;
    }

    public async Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id)
    {
        var c = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Craftsman);
        if (c is null) return null;

        var reviews = await _db.Reviews.Where(r => r.CraftsmanId == c.Id).ToListAsync();

        return new CraftsmanProfileDto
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
            AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0,
            ReviewCount = reviews.Count
        };
    }
}
