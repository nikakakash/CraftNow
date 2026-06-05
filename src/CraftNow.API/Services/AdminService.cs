using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models;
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
        // No .Include() needed — EF translates r.Booking!.CraftsmanId to
        // a SQL JOIN without materializing the Booking entity.
        var reviewsByCraftsman = await _db.Reviews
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
            Currency = AppConstants.DefaultCurrency,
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
        // Two GROUP BY queries — customer-side and craftsman-side — then
        // merge in memory. The old code only grouped by CustomerId, so a
        // craftsman's booking count was always 0.
        var customerBookings = await _db.Bookings
            .Where(b => userIds.Contains(b.CustomerId))
            .GroupBy(b => b.CustomerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var craftsmanBookings = await _db.Bookings
            .Where(b => userIds.Contains(b.CraftsmanId))
            .GroupBy(b => b.CraftsmanId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var bookingsCounts = customerBookings.Concat(craftsmanBookings)
            .GroupBy(x => x.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Sum(x => x.Count) })
            .ToList();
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

    public async Task<AdminUserDto?> GetUserByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return null;

        var bookingsCount = await _db.Bookings.CountAsync(b => b.CustomerId == id || b.CraftsmanId == id, ct);
        var jobsCount = await _db.JobRequests.CountAsync(j => j.CustomerId == id, ct);
        var reviewsCount = await _db.Reviews.CountAsync(r => r.ReviewerId == id, ct);

        return AdminUserMapper.ToDto(user, bookingsCount, jobsCount, reviewsCount);
    }

    public async Task<PaginatedResponse<AdminBookingDto>> GetBookingsAsync(
        int? status, string? search, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Bookings.Include(b => b.Customer).Include(b => b.Craftsman).AsQueryable();
        if (status.HasValue) query = query.Where(b => (int)b.Status == status.Value);

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(b =>
                EF.Functions.ILike(b.Customer.FirstName + " " + b.Customer.LastName, pattern) ||
                EF.Functions.ILike(b.Craftsman.FirstName + " " + b.Craftsman.LastName, pattern));
        }

        if (dateFrom.HasValue) query = query.Where(b => b.CreatedAt >= dateFrom.Value);
        if (dateTo.HasValue) query = query.Where(b => b.CreatedAt < dateTo.Value.AddDays(1));

        var total = await query.CountAsync(ct);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Booking> ordered = sortBy?.ToLowerInvariant() switch
        {
            "preferreddate" => desc ? query.OrderByDescending(b => b.PreferredDate) : query.OrderBy(b => b.PreferredDate),
            "status" => desc ? query.OrderByDescending(b => b.Status) : query.OrderBy(b => b.Status),
            "customername" => desc ? query.OrderByDescending(b => b.Customer.FirstName) : query.OrderBy(b => b.Customer.FirstName),
            "craftsmanname" => desc ? query.OrderByDescending(b => b.Craftsman.FirstName) : query.OrderBy(b => b.Craftsman.FirstName),
            "createdat" => desc ? query.OrderByDescending(b => b.CreatedAt) : query.OrderBy(b => b.CreatedAt),
            _ => query.OrderByDescending(b => b.CreatedAt),
        };

        var bookings = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new AdminBookingDto
            {
                Id = b.Id,
                CustomerName = b.Customer.FullName,
                CraftsmanName = b.Craftsman.FullName,
                TradeType = b.TradeType.ToString(),
                Status = b.Status.ToString(),
                Description = b.Description,
                PreferredDate = b.PreferredDate,
                CreatedAt = b.CreatedAt,
                Address = b.Address,
                ContactPhone = b.ContactPhone,
                CustomerPhone = b.Customer.PhoneNumber,
                CraftsmanPhone = b.Craftsman.PhoneNumber,
                ImageUrls = b.ImageUrls,
            })
            .ToListAsync(ct);

        return new PaginatedResponse<AdminBookingDto>
        {
            Items = bookings, TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    public async Task<PaginatedResponse<AdminJobDto>> GetJobsAsync(
        int? status, int? trade, string? search, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.JobRequests
            .Include(j => j.Customer)
            .Include(j => j.Bids).ThenInclude(b => b.Craftsman)
            .AsQueryable();
        if (status.HasValue) query = query.Where(j => (int)j.Status == status.Value);
        if (trade.HasValue) query = query.Where(j => (int)j.TradeType == trade.Value);

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(j =>
                EF.Functions.ILike(j.Customer.FirstName + " " + j.Customer.LastName, pattern) ||
                j.Bids.Any(b => b.Status == BidStatus.Accepted &&
                    EF.Functions.ILike(b.Craftsman.FirstName + " " + b.Craftsman.LastName, pattern)));
        }

        if (dateFrom.HasValue) query = query.Where(j => j.CreatedAt >= dateFrom.Value);
        if (dateTo.HasValue) query = query.Where(j => j.CreatedAt < dateTo.Value.AddDays(1));

        var total = await query.CountAsync(ct);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<JobRequest> ordered = sortBy?.ToLowerInvariant() switch
        {
            "status" => desc ? query.OrderByDescending(j => j.Status) : query.OrderBy(j => j.Status),
            "budget" => desc ? query.OrderByDescending(j => j.Budget) : query.OrderBy(j => j.Budget),
            "bidcount" => desc ? query.OrderByDescending(j => j.Bids.Count) : query.OrderBy(j => j.Bids.Count),
            "customername" => desc ? query.OrderByDescending(j => j.Customer.FirstName) : query.OrderBy(j => j.Customer.FirstName),
            "createdat" => desc ? query.OrderByDescending(j => j.CreatedAt) : query.OrderBy(j => j.CreatedAt),
            _ => query.OrderByDescending(j => j.CreatedAt),
        };

        var jobs = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(j => new AdminJobDto
            {
                Id = j.Id,
                CustomerName = j.Customer.FullName,
                CraftsmanName = j.Bids
                    .Where(b => b.Status == BidStatus.Accepted)
                    .Select(b => b.Craftsman.FirstName + " " + b.Craftsman.LastName)
                    .FirstOrDefault(),
                TradeType = j.TradeType.ToString(),
                SubCategory = j.SubCategory,
                Status = j.Status.ToString(),
                Description = j.Description,
                Budget = j.Budget,
                Address = j.Address,
                BidCount = j.Bids.Count,
                CreatedAt = j.CreatedAt,
                ContactPhone = j.ContactPhone,
                CustomerPhone = j.Customer.PhoneNumber,
                ImageUrls = j.ImageUrls,
                Urgency = j.Urgency.ToString(),
                Bids = j.Bids.Select(b => new AdminBidDto
                {
                    Id = b.Id,
                    CraftsmanName = b.Craftsman.FirstName + " " + b.Craftsman.LastName,
                    Price = b.Price,
                    Message = b.Message,
                    ProposedDate = b.ProposedDate,
                    Status = b.Status.ToString(),
                    CreatedAt = b.CreatedAt,
                }).ToList(),
            })
            .ToListAsync(ct);

        return new PaginatedResponse<AdminJobDto>
        {
            Items = jobs, TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    public async Task<PaginatedResponse<AdminReviewDto>> GetReviewsAsync(
        string? search, int? minRating, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Reviews.Include(r => r.Reviewer).Include(r => r.Craftsman).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.Reviewer.FirstName + " " + r.Reviewer.LastName, pattern) ||
                EF.Functions.ILike(r.Craftsman.FirstName + " " + r.Craftsman.LastName, pattern));
        }

        if (minRating.HasValue) query = query.Where(r => r.Rating >= minRating.Value);
        if (dateFrom.HasValue) query = query.Where(r => r.CreatedAt >= dateFrom.Value);
        if (dateTo.HasValue) query = query.Where(r => r.CreatedAt < dateTo.Value.AddDays(1));

        var total = await query.CountAsync(ct);
        var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Review> ordered = sortBy?.ToLowerInvariant() switch
        {
            "rating" => desc ? query.OrderByDescending(r => r.Rating) : query.OrderBy(r => r.Rating),
            "reviewername" => desc ? query.OrderByDescending(r => r.Reviewer.FirstName) : query.OrderBy(r => r.Reviewer.FirstName),
            "craftsmanname" => desc ? query.OrderByDescending(r => r.Craftsman.FirstName) : query.OrderBy(r => r.Craftsman.FirstName),
            "createdat" => desc ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt),
            _ => query.OrderByDescending(r => r.CreatedAt),
        };

        var reviews = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new AdminReviewDto
            {
                Id = r.Id,
                ReviewerName = r.Reviewer.FullName,
                CraftsmanName = r.Craftsman.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
            })
            .ToListAsync(ct);

        return new PaginatedResponse<AdminReviewDto>
        {
            Items = reviews, TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    public async Task<PaginatedResponse<AdminAuditEntryDto>> GetAuditAsync(
        string? action, string? targetType, Guid? adminId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = _db.AdminActions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (!string.IsNullOrWhiteSpace(targetType)) query = query.Where(a => a.TargetType == targetType);
        if (adminId.HasValue) query = query.Where(a => a.AdminId == adminId.Value);

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AdminAuditEntryDto
            {
                Id = a.Id,
                AdminId = a.AdminId,
                AdminEmail = a.AdminEmail,
                Action = a.Action,
                TargetType = a.TargetType,
                TargetId = a.TargetId,
                Details = a.Details,
                Ip = a.Ip,
                CreatedAt = a.CreatedAt,
            })
            .ToListAsync(ct);

        return new PaginatedResponse<AdminAuditEntryDto>
        {
            Items = rows, TotalCount = total, Page = page, PageSize = pageSize
        };
    }

    public async Task<PaginatedResponse<AdminCreditBalanceDto>> GetCreditBalancesAsync(
        int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.CreditBalances
            .Include(cb => cb.Craftsman)
            .OrderByDescending(cb => cb.UpdatedAt);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(cb => new AdminCreditBalanceDto
            {
                CraftsmanId = cb.CraftsmanId,
                CraftsmanName = cb.Craftsman != null
                    ? cb.Craftsman.FirstName + " " + cb.Craftsman.LastName
                    : "Unknown",
                Balance = cb.Balance,
                UpdatedAt = cb.UpdatedAt,
            })
            .ToListAsync(ct);

        return new PaginatedResponse<AdminCreditBalanceDto>
        {
            Items = items, TotalCount = total, Page = page, PageSize = pageSize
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
        PortfolioUrls = u.PortfolioUrls,
    };
}
