using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class CraftsmanService : ICraftsmanService
{
    private readonly ApplicationDbContext _db;

    public CraftsmanService(ApplicationDbContext db) => _db = db;

    public async Task<PaginatedResponse<CraftsmanProfileDto>> GetCraftsmenAsync(TradeType? trade = null, string? search = null, int page = 1, int pageSize = 20)
    {
        var allCraftsmen = await _db.Users
            .Where(u => u.Role == UserRole.Craftsman)
            .ToListAsync();

        var craftsmen = trade.HasValue
            ? allCraftsmen.Where(u => u.Trades.Contains(trade.Value)).ToList()
            : allCraftsmen;

        if (!string.IsNullOrWhiteSpace(search))
        {
            craftsmen = craftsmen.Where(u =>
                u.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                u.LastName.Contains(search, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        var totalCount = craftsmen.Count;
        var paged = craftsmen.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var result = new List<CraftsmanProfileDto>();
        foreach (var c in paged)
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
                PortfolioUrls = c.PortfolioUrls,
                IsVerified = c.IsVerified,
                AvailabilitySchedule = c.AvailabilityScheduleJson,
            });
        }

        return new PaginatedResponse<CraftsmanProfileDto>
        {
            Items = result,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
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
            AvailabilityNote = c.AvailabilityNote,
            AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0,
            ReviewCount = reviews.Count,
            PortfolioUrls = c.PortfolioUrls,
            IsVerified = c.IsVerified,
            AvailabilitySchedule = c.AvailabilityScheduleJson,
        };
    }
}
