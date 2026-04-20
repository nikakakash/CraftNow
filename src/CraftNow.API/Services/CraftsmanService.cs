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

    public async Task<PaginatedResponse<CraftsmanProfileDto>> GetCraftsmenAsync(
        TradeType? trade = null,
        string? search = null,
        int page = 1,
        int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Craftsman);

        if (trade.HasValue)
        {
            var tradeInt = (int)trade.Value;
            query = query.Where(u => u.TradeIds.Contains(tradeInt));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.FirstName, pattern) ||
                EF.Functions.ILike(u.LastName, pattern));
        }

        var totalCount = await query.CountAsync();

        var raw = await query
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new CraftsmanProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                PhoneNumber = u.PhoneNumber,
                City = u.City,
                TradeIds = u.TradeIds,
                Bio = u.Bio,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                IsAvailable = u.IsAvailable,
                AvailabilityNote = u.AvailabilityNote,
                AverageRating = _db.Reviews
                    .Where(r => r.CraftsmanId == u.Id)
                    .Select(r => (double?)r.Rating)
                    .Average() ?? 0,
                ReviewCount = _db.Reviews.Count(r => r.CraftsmanId == u.Id),
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
            })
            .ToListAsync();

        var items = raw.Select(MapToDto).ToList();

        return new PaginatedResponse<CraftsmanProfileDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id)
    {
        var raw = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.Role == UserRole.Craftsman)
            .Select(u => new CraftsmanProjection
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                PhoneNumber = u.PhoneNumber,
                City = u.City,
                TradeIds = u.TradeIds,
                Bio = u.Bio,
                ProfilePhotoUrl = u.ProfilePhotoUrl,
                IsAvailable = u.IsAvailable,
                AvailabilityNote = u.AvailabilityNote,
                AverageRating = _db.Reviews
                    .Where(r => r.CraftsmanId == u.Id)
                    .Select(r => (double?)r.Rating)
                    .Average() ?? 0,
                ReviewCount = _db.Reviews.Count(r => r.CraftsmanId == u.Id),
                PortfolioUrls = u.PortfolioUrls,
                IsVerified = u.IsVerified,
                AvailabilitySchedule = u.AvailabilityScheduleJson,
            })
            .FirstOrDefaultAsync();

        return raw is null ? null : MapToDto(raw);
    }

    private static CraftsmanProfileDto MapToDto(CraftsmanProjection p) => new()
    {
        Id = p.Id,
        FullName = p.FirstName + " " + p.LastName,
        PhoneNumber = p.PhoneNumber ?? "",
        WhatsAppLink = p.PhoneNumber != null
            ? "https://wa.me/" + p.PhoneNumber.Replace("+", "").Replace(" ", "")
            : string.Empty,
        City = p.City,
        Trades = p.TradeIds.Select(i => (TradeType)i).ToList(),
        Bio = p.Bio,
        ProfilePhotoUrl = p.ProfilePhotoUrl,
        IsAvailable = p.IsAvailable,
        AvailabilityNote = p.AvailabilityNote,
        AverageRating = p.AverageRating,
        ReviewCount = p.ReviewCount,
        PortfolioUrls = p.PortfolioUrls,
        IsVerified = p.IsVerified,
        AvailabilitySchedule = p.AvailabilitySchedule,
    };

    private sealed class CraftsmanProjection
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string City { get; set; } = string.Empty;
        public List<int> TradeIds { get; set; } = [];
        public string? Bio { get; set; }
        public string? ProfilePhotoUrl { get; set; }
        public bool IsAvailable { get; set; }
        public string? AvailabilityNote { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public List<string> PortfolioUrls { get; set; } = [];
        public bool IsVerified { get; set; }
        public string? AvailabilitySchedule { get; set; }
    }
}
