using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMessageService _messageService;
    private readonly IHubContext<ChatHub> _hubContext;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IMessageService messageService, IHubContext<ChatHub> hubContext)
    {
        _db = db;
        _userManager = userManager;
        _messageService = messageService;
        _hubContext = hubContext;
    }

    // ===== STATS =====
    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats()
    {
        var stats = new AdminStatsDto
        {
            TotalUsers = await _db.Users.CountAsync(),
            TotalCraftsmen = await _db.Users.CountAsync(u => u.Role == UserRole.Craftsman),
            TotalCustomers = await _db.Users.CountAsync(u => u.Role == UserRole.Customer),
            TotalBookings = await _db.Bookings.CountAsync(),
            TotalJobs = await _db.JobRequests.CountAsync(),
            TotalReviews = await _db.Reviews.CountAsync(),
            TotalBids = await _db.Bids.CountAsync(),
            PendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            OpenJobs = await _db.JobRequests.CountAsync(j => j.Status == JobRequestStatus.Open),
            CompletedBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed),
            CompletedJobs = await _db.JobRequests.CountAsync(j => j.Status == JobRequestStatus.Completed),
        };

        // Bookings by status
        var bookingStatuses = await _db.Bookings.GroupBy(b => b.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        stats.BookingsByStatus = bookingStatuses.ToDictionary(x => x.Status.ToString(), x => x.Count);

        // Jobs by trade
        var jobTrades = await _db.JobRequests.GroupBy(j => j.TradeType).Select(g => new { Trade = g.Key, Count = g.Count() }).ToListAsync();
        stats.JobsByTrade = jobTrades.ToDictionary(x => x.Trade.ToString(), x => x.Count);

        // Recent users (last 10)
        var recentUsers = await _db.Users.OrderByDescending(u => u.CreatedAt).Take(10).ToListAsync();
        stats.RecentUsers = recentUsers.Select(u => MapUserToDto(u, 0, 0, 0)).ToList();

        return Ok(stats);
    }

    // ===== USERS =====
    [HttpGet("users")]
    public async Task<ActionResult<PaginatedResponse<AdminUserDto>>> GetUsers(
        [FromQuery] string? role, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.Users.AsQueryable();

        if (!string.IsNullOrEmpty(role))
        {
            if (Enum.TryParse<UserRole>(role, true, out var userRole))
                query = query.Where(u => u.Role == userRole);
        }

        var allUsers = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            allUsers = allUsers.Where(u =>
                u.FullName.ToLower().Contains(s) ||
                (u.Email ?? "").ToLower().Contains(s) ||
                (u.PhoneNumber ?? "").Contains(s)
            ).ToList();
        }

        var totalCount = allUsers.Count;
        var users = allUsers.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        // Get counts for each user
        var userIds = users.Select(u => u.Id).ToList();
        var bookingsCounts = await _db.Bookings
            .Where(b => userIds.Contains(b.CustomerId) || userIds.Contains(b.CraftsmanId))
            .GroupBy(b => b.CustomerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();
        var jobsCounts = await _db.JobRequests
            .Where(j => userIds.Contains(j.CustomerId))
            .GroupBy(j => j.CustomerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();
        var reviewsCounts = await _db.Reviews
            .Where(r => userIds.Contains(r.ReviewerId))
            .GroupBy(r => r.ReviewerId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var items = users.Select(u => MapUserToDto(u,
            bookingsCounts.FirstOrDefault(b => b.UserId == u.Id)?.Count ?? 0,
            jobsCounts.FirstOrDefault(j => j.UserId == u.Id)?.Count ?? 0,
            reviewsCounts.FirstOrDefault(r => r.UserId == u.Id)?.Count ?? 0
        )).ToList();

        return Ok(new PaginatedResponse<AdminUserDto> { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize });
    }

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<AdminUserDto>> GetUser(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var bookingsCount = await _db.Bookings.CountAsync(b => b.CustomerId == id || b.CraftsmanId == id);
        var jobsCount = await _db.JobRequests.CountAsync(j => j.CustomerId == id);
        var reviewsCount = await _db.Reviews.CountAsync(r => r.ReviewerId == id);

        return Ok(MapUserToDto(user, bookingsCount, jobsCount, reviewsCount));
    }

    [HttpPatch("users/{id:guid}")]
    public async Task<ActionResult> UpdateUser(Guid id, [FromBody] AdminUpdateUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        if (request.IsBanned.HasValue) user.IsBanned = request.IsBanned.Value;
        if (request.IsVerified.HasValue) user.IsVerified = request.IsVerified.Value;
        if (request.Role.HasValue && Enum.IsDefined(typeof(UserRole), request.Role.Value))
            user.Role = (UserRole)request.Role.Value;

        await _db.SaveChangesAsync();
        return Ok(new { message = "User updated." });
    }

    [HttpDelete("users/{id:guid}")]
    public async Task<ActionResult> DeleteUser(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        // Remove related data
        _db.Reviews.RemoveRange(_db.Reviews.Where(r => r.ReviewerId == id || r.CraftsmanId == id));
        _db.Bids.RemoveRange(_db.Bids.Where(b => b.CraftsmanId == id));
        _db.Bookings.RemoveRange(_db.Bookings.Where(b => b.CustomerId == id || b.CraftsmanId == id));
        _db.JobRequests.RemoveRange(_db.JobRequests.Where(j => j.CustomerId == id));
        _db.Favorites.RemoveRange(_db.Favorites.Where(f => f.UserId == id || f.CraftsmanId == id));
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("users/{id:guid}/make-admin")]
    public async Task<ActionResult> MakeAdmin(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        await _userManager.AddToRoleAsync(user, "Admin");
        return Ok(new { message = "User promoted to admin." });
    }

    // ===== BOOKINGS =====
    [HttpGet("bookings")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetBookings(
        [FromQuery] int? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.Bookings.Include(b => b.Customer).Include(b => b.Craftsman).AsQueryable();
        if (status.HasValue) query = query.Where(b => (int)b.Status == status.Value);

        var total = await query.CountAsync();
        var bookings = await query.OrderByDescending(b => b.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = bookings.Select(b => new {
            b.Id, CustomerName = b.Customer.FullName, CraftsmanName = b.Craftsman.FullName,
            TradeType = b.TradeType.ToString(), Status = b.Status.ToString(), b.Description, b.PreferredDate, b.CreatedAt, b.Address
        });

        return Ok(new PaginatedResponse<object> { Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize });
    }

    [HttpPatch("bookings/{id:guid}/status")]
    public async Task<ActionResult> UpdateBookingStatus(Guid id, [FromBody] Models.DTOs.Booking.UpdateBookingStatusRequest request)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();
        booking.Status = request.Status;
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Booking status updated." });
    }

    // ===== JOBS =====
    [HttpGet("jobs")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetJobs(
        [FromQuery] int? status, [FromQuery] int? trade, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.JobRequests.Include(j => j.Customer).Include(j => j.Bids).AsQueryable();
        if (status.HasValue) query = query.Where(j => (int)j.Status == status.Value);
        if (trade.HasValue) query = query.Where(j => (int)j.TradeType == trade.Value);

        var total = await query.CountAsync();
        var jobs = await query.OrderByDescending(j => j.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = jobs.Select(j => new {
            j.Id, CustomerName = j.Customer.FullName, TradeType = j.TradeType.ToString(),
            j.SubCategory, Status = j.Status.ToString(), j.Description, j.Budget, j.Address,
            BidCount = j.Bids.Count, j.CreatedAt
        });

        return Ok(new PaginatedResponse<object> { Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize });
    }

    [HttpDelete("jobs/{id:guid}")]
    public async Task<ActionResult> DeleteJob(Guid id)
    {
        var job = await _db.JobRequests.Include(j => j.Bids).FirstOrDefaultAsync(j => j.Id == id);
        if (job is null) return NotFound();
        _db.Bids.RemoveRange(job.Bids);
        _db.JobRequests.Remove(job);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== REVIEWS =====
    [HttpGet("reviews")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetReviews(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var total = await _db.Reviews.CountAsync();
        var reviews = await _db.Reviews.Include(r => r.Reviewer).Include(r => r.Craftsman)
            .OrderByDescending(r => r.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = reviews.Select(r => new {
            r.Id, ReviewerName = r.Reviewer.FullName, CraftsmanName = r.Craftsman.FullName,
            r.Rating, r.Comment, r.CreatedAt
        });

        return Ok(new PaginatedResponse<object> { Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize });
    }

    [HttpDelete("reviews/{id:guid}")]
    public async Task<ActionResult> DeleteReview(Guid id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== VERIFICATIONS =====
    [HttpGet("verifications")]
    public async Task<ActionResult<PaginatedResponse<AdminUserDto>>> GetPendingVerifications(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var query = _db.Users
            .Where(u => u.VerificationStatus == VerificationStatus.Pending)
            .OrderBy(u => u.CreatedAt);

        var total = await query.CountAsync();
        var users = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = users.Select(u => MapUserToDto(u, 0, 0, 0)).ToList();

        return Ok(new PaginatedResponse<AdminUserDto>
        {
            Items = items, TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpPost("users/{id:guid}/verify-decision")]
    public async Task<ActionResult> VerifyDecision(Guid id, [FromBody] VerifyDecisionRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        // Get admin user ID for sending message
        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        if (request.Approved)
        {
            user.VerificationStatus = VerificationStatus.Approved;
            user.IsVerified = true;
            user.VerificationDeniedReason = null;

            await _db.SaveChangesAsync();

            // Send approval message + push via SignalR
            var approvalMsg = await _messageService.SendMessageAsync(adminId, id,
                "✅ თქვენი ვერიფიკაცია დამტკიცებულია! / Your verification has been approved! You now have a verified badge on your profile.");
            var connId = ChatHub.GetConnectionId(id.ToString());
            if (connId != null)
                await _hubContext.Clients.Client(connId).SendAsync("ReceiveMessage", approvalMsg);
        }
        else
        {
            user.VerificationStatus = VerificationStatus.Denied;
            user.IsVerified = false;
            user.VerificationDeniedReason = request.Reason;

            await _db.SaveChangesAsync();

            // Send denial message + push via SignalR
            var reason = !string.IsNullOrEmpty(request.Reason) ? request.Reason : "No reason provided";
            var denialMsg = await _messageService.SendMessageAsync(adminId, id,
                $"❌ თქვენი ვერიფიკაცია უარყოფილია. / Your verification has been denied.\n\nმიზეზი / Reason: {reason}\n\nგთხოვთ ატვირთოთ ახალი დოკუმენტი. / Please upload a new document.");
            var connId = ChatHub.GetConnectionId(id.ToString());
            if (connId != null)
                await _hubContext.Clients.Client(connId).SendAsync("ReceiveMessage", denialMsg);
        }

        return Ok(new { message = "Verification decision saved." });
    }

    // ===== HELPER =====
    private static AdminUserDto MapUserToDto(ApplicationUser u, int bookings, int jobs, int reviews) => new()
    {
        Id = u.Id, FullName = u.FullName, Email = u.Email ?? "", PhoneNumber = u.PhoneNumber ?? "",
        Role = u.Role.ToString(), City = u.City, Trades = u.Trades.Select(t => (int)t).ToList(),
        IsAvailable = u.IsAvailable, IsBanned = u.IsBanned, IsVerified = u.IsVerified,
        ProfilePhotoUrl = u.ProfilePhotoUrl, Bio = u.Bio, CreatedAt = u.CreatedAt,
        BookingsCount = bookings, JobsCount = jobs, ReviewsCount = reviews,
        VerificationDocumentUrl = u.VerificationDocumentUrl,
        VerificationStatus = u.VerificationStatus.ToString(),
        VerificationDeniedReason = u.VerificationDeniedReason,
    };
}
