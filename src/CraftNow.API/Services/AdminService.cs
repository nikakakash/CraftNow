using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class AdminService : IAdminService
{
    private readonly ApplicationDbContext _db;

    public AdminService(ApplicationDbContext db) => _db = db;

    public async Task<AnalyticsDto> GetAnalyticsAsync(int days, CancellationToken ct = default)
    {
        days = Math.Clamp(days, 1, 365);
        var since = DateTime.UtcNow.Date.AddDays(-days + 1);

        var bookingsRaw = await _db.Bookings
            .Where(b => b.CreatedAt >= since)
            .GroupBy(b => b.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var jobsRaw = await _db.JobRequests
            .Where(j => j.CreatedAt >= since)
            .GroupBy(j => j.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var signupsRaw = await _db.Users
            .Where(u => u.CreatedAt >= since)
            .GroupBy(u => u.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var topCraftsmen = await _db.Bookings
            .Where(b => b.Status == BookingStatus.Completed)
            .GroupBy(b => b.CraftsmanId)
            .Select(g => new { CraftsmanId = g.Key, Completed = g.Count() })
            .OrderByDescending(x => x.Completed)
            .Take(10)
            .ToListAsync(ct);

        var craftsmanIds = topCraftsmen.Select(t => t.CraftsmanId).ToList();
        var craftsmanUsers = await _db.Users
            .Where(u => craftsmanIds.Contains(u.Id))
            .ToListAsync(ct);
        var openByCraftsman = await _db.Bookings
            .Where(b => craftsmanIds.Contains(b.CraftsmanId) && b.Status == BookingStatus.Accepted)
            .GroupBy(b => b.CraftsmanId)
            .Select(g => new { CraftsmanId = g.Key, Open = g.Count() })
            .ToListAsync(ct);
        var reviewsByCraftsman = await _db.Reviews
            .Include(r => r.Booking)
            .Where(r => r.Booking != null && craftsmanIds.Contains(r.Booking.CraftsmanId))
            .GroupBy(r => r.Booking!.CraftsmanId)
            .Select(g => new { CraftsmanId = g.Key, Avg = g.Average(r => r.Rating), Count = g.Count() })
            .ToListAsync(ct);

        var topDtos = topCraftsmen.Select(t =>
        {
            var user = craftsmanUsers.FirstOrDefault(u => u.Id == t.CraftsmanId);
            var open = openByCraftsman.FirstOrDefault(x => x.CraftsmanId == t.CraftsmanId)?.Open ?? 0;
            var rev = reviewsByCraftsman.FirstOrDefault(x => x.CraftsmanId == t.CraftsmanId);
            return new TopCraftsmanDto
            {
                Id = t.CraftsmanId,
                FullName = user?.FullName ?? "(unknown)",
                CompletedBookings = t.Completed,
                OpenBookings = open,
                AverageRating = rev?.Avg,
                ReviewCount = rev?.Count ?? 0,
            };
        }).ToList();

        var tradeBreakdown = await _db.Bookings
            .GroupBy(b => b.TradeType)
            .Select(g => new { Trade = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var grossBookingValue = await _db.Payments.SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        var grossPaidValue = await _db.Payments
            .Where(p => p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        var pendingPayments = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Pending, ct);
        var paidPayments = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Paid, ct);

        return new AnalyticsDto
        {
            Days = days,
            BookingsPerDay = FillZeros(bookingsRaw, x => x.Date, x => x.Count, since, days),
            JobsPerDay = FillZeros(jobsRaw, x => x.Date, x => x.Count, since, days),
            SignupsPerDay = FillZeros(signupsRaw, x => x.Date, x => x.Count, since, days),
            TopCraftsmen = topDtos,
            BookingsByTrade = tradeBreakdown
                .Select(x => new TradeCountDto
                {
                    TradeId = (int)x.Trade,
                    TradeName = x.Trade.ToString(),
                    Count = x.Count
                }).ToList(),
            GrossBookingValue = grossBookingValue,
            GrossPaidValue = grossPaidValue,
            PendingPayments = pendingPayments,
            PaidPayments = paidPayments,
        };
    }

    public async Task<CustomerCrmDto?> GetCustomerCrmAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return null;

        // Project counts directly in SQL — the previous implementation loaded every
        // booking row into memory just to count statuses (classic N+1/overfetch).
        var bookingAgg = await _db.Bookings
            .Where(b => b.CustomerId == userId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Completed = g.Count(b => b.Status == BookingStatus.Completed),
                LastAt = (DateTime?)g.Max(b => b.CreatedAt)
            })
            .FirstOrDefaultAsync(ct);

        var jobCount = await _db.JobRequests.CountAsync(j => j.CustomerId == userId, ct);
        var reviewCount = await _db.Reviews.CountAsync(r => r.ReviewerId == userId, ct);
        var lifetimeSpend = await _db.Payments
            .Where(p => p.Booking != null && p.Booking.CustomerId == userId && p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

        return new CustomerCrmDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.PhoneNumber,
            City = user.City,
            CreatedAt = user.CreatedAt,
            LastBookingAt = bookingAgg?.LastAt,
            TotalBookings = bookingAgg?.Total ?? 0,
            CompletedBookings = bookingAgg?.Completed ?? 0,
            TotalJobRequests = jobCount,
            ReviewsLeft = reviewCount,
            LifetimeSpend = lifetimeSpend,
            Currency = "GEL",
        };
    }

    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var stats = new AdminStatsDto
        {
            TotalUsers = await _db.Users.CountAsync(ct),
            TotalCraftsmen = await _db.Users.CountAsync(u => u.Role == UserRole.Craftsman, ct),
            TotalCustomers = await _db.Users.CountAsync(u => u.Role == UserRole.Customer, ct),
            TotalBookings = await _db.Bookings.CountAsync(ct),
            TotalJobs = await _db.JobRequests.CountAsync(ct),
            TotalReviews = await _db.Reviews.CountAsync(ct),
            TotalBids = await _db.Bids.CountAsync(ct),
            PendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending, ct),
            OpenJobs = await _db.JobRequests.CountAsync(j => j.Status == JobRequestStatus.Open, ct),
            CompletedBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed, ct),
            CompletedJobs = await _db.JobRequests.CountAsync(j => j.Status == JobRequestStatus.Completed, ct),
        };

        var bookingStatuses = await _db.Bookings
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        stats.BookingsByStatus = bookingStatuses.ToDictionary(x => x.Status.ToString(), x => x.Count);

        var jobTrades = await _db.JobRequests
            .GroupBy(j => j.TradeType)
            .Select(g => new { Trade = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        stats.JobsByTrade = jobTrades.ToDictionary(x => x.Trade.ToString(), x => x.Count);

        var recentUsers = await _db.Users
            .OrderByDescending(u => u.CreatedAt)
            .Take(10)
            .ToListAsync(ct);
        stats.RecentUsers = recentUsers.Select(u => AdminUserMapper.ToDto(u, 0, 0, 0)).ToList();

        return stats;
    }

    public async Task<PaginatedResponse<AdminUserDto>> GetUsersAsync(
        string? role, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, true, out var userRole))
            query = query.Where(u => u.Role == userRole);

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.FirstName + " " + u.LastName, pattern) ||
                EF.Functions.ILike(u.Email ?? "", pattern) ||
                EF.Functions.ILike(u.PhoneNumber ?? "", pattern));
        }

        var totalCount = await query.CountAsync(ct);
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var userIds = users.Select(u => u.Id).ToList();
        var bookingsCounts = await _db.Bookings
            .Where(b => userIds.Contains(b.CustomerId) || userIds.Contains(b.CraftsmanId))
            .GroupBy(b => b.CustomerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var jobsCounts = await _db.JobRequests
            .Where(j => userIds.Contains(j.CustomerId))
            .GroupBy(j => j.CustomerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var reviewsCounts = await _db.Reviews
            .Where(r => userIds.Contains(r.ReviewerId))
            .GroupBy(r => r.ReviewerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var items = users.Select(u => AdminUserMapper.ToDto(u,
            bookingsCounts.FirstOrDefault(b => b.UserId == u.Id)?.Count ?? 0,
            jobsCounts.FirstOrDefault(j => j.UserId == u.Id)?.Count ?? 0,
            reviewsCounts.FirstOrDefault(r => r.UserId == u.Id)?.Count ?? 0
        )).ToList();

        return new PaginatedResponse<AdminUserDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    /// <summary>
    /// Expands a sparse per-day aggregation into a dense timeline: every date between
    /// <paramref name="since"/> and <paramref name="since"/>+<paramref name="days"/> gets
    /// an entry, with zero-fill for days that saw no activity.
    /// </summary>
    private static List<DailyCount> FillZeros<T>(
        IEnumerable<T> raw,
        Func<T, DateTime> dateSel,
        Func<T, int> countSel,
        DateTime since,
        int days)
    {
        var map = raw.ToDictionary(dateSel, countSel);
        var buckets = new List<DailyCount>(days);
        for (var d = 0; d < days; d++)
        {
            var date = since.AddDays(d);
            buckets.Add(new DailyCount
            {
                Date = DateOnly.FromDateTime(date),
                Count = map.GetValueOrDefault(date),
            });
        }
        return buckets;
    }
}

internal static class AdminUserMapper
{
    public static AdminUserDto ToDto(ApplicationUser u, int bookings, int jobs, int reviews) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? "",
        PhoneNumber = u.PhoneNumber ?? "",
        Role = u.Role.ToString(),
        City = u.City,
        Trades = u.Trades.Select(t => (int)t).ToList(),
        IsAvailable = u.IsAvailable,
        IsBanned = u.IsBanned,
        IsVerified = u.IsVerified,
        ProfilePhotoUrl = u.ProfilePhotoUrl,
        Bio = u.Bio,
        CreatedAt = u.CreatedAt,
        BookingsCount = bookings,
        JobsCount = jobs,
        ReviewsCount = reviews,
        VerificationDocumentUrl = u.VerificationDocumentUrl,
        VerificationStatus = u.VerificationStatus.ToString(),
        VerificationDeniedReason = u.VerificationDeniedReason,
    };
}
