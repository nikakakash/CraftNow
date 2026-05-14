using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using CraftNow.API.Data;
using CraftNow.API.Hubs;
using CraftNow.API.Infrastructure;
using CraftNow.API.Infrastructure.Security;
using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAdminService _adminService;
    private readonly IMessageService _messageService;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly IMemoryCache _cache;
    private readonly IAuditLogger _audit;
    private readonly ICreditService _creditService;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAdminService adminService,
        IMessageService messageService,
        IHubContext<ChatHub> hubContext,
        IRefreshTokenService refreshTokens,
        IMemoryCache cache,
        IAuditLogger audit,
        ICreditService creditService)
    {
        _db = db;
        _userManager = userManager;
        _adminService = adminService;
        _messageService = messageService;
        _hubContext = hubContext;
        _refreshTokens = refreshTokens;
        _cache = cache;
        _audit = audit;
        _creditService = creditService;
    }

    // ===== READ-ONLY AGGREGATES (delegated to AdminService) =====

    [HttpGet("analytics")]
    public async Task<ActionResult<AnalyticsDto>> GetAnalytics([FromQuery] int days = 30)
        => Ok(await _adminService.GetAnalyticsAsync(days, HttpContext?.RequestAborted ?? CancellationToken.None));

    [HttpGet("customers/{id:guid}/crm")]
    public async Task<ActionResult<CustomerCrmDto>> GetCustomerCrm(Guid id)
    {
        var crm = await _adminService.GetCustomerCrmAsync(id, HttpContext?.RequestAborted ?? CancellationToken.None);
        return crm is null ? NotFound() : Ok(crm);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats()
        => Ok(await _adminService.GetStatsAsync(HttpContext?.RequestAborted ?? CancellationToken.None));

    [HttpGet("users")]
    public async Task<ActionResult<PaginatedResponse<AdminUserDto>>> GetUsers(
        [FromQuery] string? role, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _adminService.GetUsersAsync(role, search, page, pageSize, HttpContext?.RequestAborted ?? CancellationToken.None));

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<AdminUserDto>> GetUser(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var bookingsCount = await _db.Bookings.CountAsync(b => b.CustomerId == id || b.CraftsmanId == id);
        var jobsCount = await _db.JobRequests.CountAsync(j => j.CustomerId == id);
        var reviewsCount = await _db.Reviews.CountAsync(r => r.ReviewerId == id);

        return Ok(AdminUserMapper.ToDto(user, bookingsCount, jobsCount, reviewsCount));
    }

    // ===== USER MUTATIONS =====

    [HttpPatch("users/{id:guid}")]
    public async Task<ActionResult> UpdateUser(Guid id, [FromBody] AdminUpdateUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var nowBanning = request.IsBanned == true && !user.IsBanned;
        var nowUnbanning = request.IsBanned == false && user.IsBanned;
        var roleChanging = request.Role.HasValue
            && Enum.IsDefined(typeof(UserRole), request.Role.Value)
            && (UserRole)request.Role.Value != user.Role;
        var verificationChanging = request.IsVerified.HasValue && request.IsVerified.Value != user.IsVerified;

        if (request.IsBanned.HasValue) user.IsBanned = request.IsBanned.Value;
        if (request.IsVerified.HasValue)
        {
            user.IsVerified = request.IsVerified.Value;
            user.VerificationStatus = request.IsVerified.Value
                ? VerificationStatus.Approved
                : VerificationStatus.None;
            user.VerificationDeniedReason = null;
        }
        if (request.Role.HasValue && Enum.IsDefined(typeof(UserRole), request.Role.Value))
            user.Role = (UserRole)request.Role.Value;

        await _db.SaveChangesAsync();

        // Ban takes effect immediately: drop refresh tokens + bust block-cache so outstanding
        // JWTs stop authorising the account on their next request.
        if (nowBanning)
        {
            await _refreshTokens.RevokeAllForUserAsync(user.Id);
            BanEnforcementMiddleware.InvalidateUser(_cache, user.Id);
            await AuditAsync("user.ban", "User", user.Id);
        }
        if (nowUnbanning)
        {
            BanEnforcementMiddleware.InvalidateUser(_cache, user.Id);
            await AuditAsync("user.unban", "User", user.Id);
        }
        if (roleChanging)
            await AuditAsync("user.role_change", "User", user.Id, $"new={user.Role}");
        if (verificationChanging)
        {
            await AuditAsync(user.IsVerified ? "user.verify" : "user.unverify", "User", user.Id);

            var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var sysMsg = user.IsVerified
                ? "✅ თქვენი ვერიფიკაცია დამტკიცებულია! / Your verification has been approved! You now have a verified badge on your profile."
                : "❌ თქვენი ვერიფიკაცია გაუქმებულია. / Your verification has been revoked.";
            var msg = await _messageService.SendMessageAsync(adminId, user.Id, sysMsg, isSystem: true);
            await _hubContext.Clients.User(user.Id.ToString()).SendAsync("ReceiveMessage", msg);
        }

        return Ok(new { message = "User updated." });
    }

    /// <summary>
    /// Soft-deletes a user and cascades the soft-delete to their reviews, bookings, and job requests.
    /// Hard-deletes favorites and bids (those don't carry IsDeleted flags).
    /// Use <c>POST users/{id}/purge</c> to hard-delete for compliance / "right to be forgotten".
    /// </summary>
    [HttpDelete("users/{id:guid}")]
    public async Task<ActionResult> DeleteUser(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var now = DateTime.UtcNow;

        await _db.Reviews.Where(r => r.ReviewerId == id || r.CraftsmanId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsDeleted, true).SetProperty(r => r.DeletedAt, now));
        await _db.Bookings.Where(b => b.CustomerId == id || b.CraftsmanId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.IsDeleted, true).SetProperty(b => b.DeletedAt, now));
        await _db.JobRequests.Where(j => j.CustomerId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.IsDeleted, true).SetProperty(j => j.DeletedAt, now));

        _db.Bids.RemoveRange(_db.Bids.Where(b => b.CraftsmanId == id));
        _db.Favorites.RemoveRange(_db.Favorites.Where(f => f.UserId == id || f.CraftsmanId == id));

        user.IsDeleted = true;
        user.DeletedAt = now;

        await _db.SaveChangesAsync();

        await _refreshTokens.RevokeAllForUserAsync(user.Id);
        BanEnforcementMiddleware.InvalidateUser(_cache, user.Id);
        await AuditAsync("user.soft_delete", "User", user.Id);

        return NoContent();
    }

    /// <summary>Hard-deletes a user and all their data. Use only for GDPR-style purge requests.</summary>
    [HttpPost("users/{id:guid}/purge")]
    public async Task<ActionResult> PurgeUser(Guid id)
    {
        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        _db.Reviews.RemoveRange(_db.Reviews.IgnoreQueryFilters().Where(r => r.ReviewerId == id || r.CraftsmanId == id));
        _db.Bids.RemoveRange(_db.Bids.Where(b => b.CraftsmanId == id));
        _db.Bookings.RemoveRange(_db.Bookings.IgnoreQueryFilters().Where(b => b.CustomerId == id || b.CraftsmanId == id));
        _db.JobRequests.RemoveRange(_db.JobRequests.IgnoreQueryFilters().Where(j => j.CustomerId == id));
        _db.Favorites.RemoveRange(_db.Favorites.Where(f => f.UserId == id || f.CraftsmanId == id));
        _db.Users.Remove(user);

        await _db.SaveChangesAsync();
        await AuditAsync("user.purge", "User", id);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/make-admin")]
    public async Task<ActionResult> MakeAdmin(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        await _userManager.AddToRoleAsync(user, "Admin");
        await AuditAsync("user.make_admin", "User", id);

        return Ok(new { message = "User promoted to admin." });
    }

    // ===== BOOKINGS =====

    [HttpGet("bookings")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetBookings(
        [FromQuery] int? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(page, 1);

        var query = _db.Bookings.Include(b => b.Customer).Include(b => b.Craftsman).AsQueryable();
        if (status.HasValue) query = query.Where(b => (int)b.Status == status.Value);

        var total = await query.CountAsync();
        var bookings = await query.OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = bookings.Select(b => new
        {
            b.Id,
            CustomerName = b.Customer.FullName,
            CraftsmanName = b.Craftsman.FullName,
            TradeType = b.TradeType.ToString(),
            Status = b.Status.ToString(),
            b.Description, b.PreferredDate, b.CreatedAt, b.Address
        });

        return Ok(new PaginatedResponse<object>
        {
            Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpPatch("bookings/{id:guid}/status")]
    public async Task<ActionResult> UpdateBookingStatus(Guid id, [FromBody] UpdateBookingStatusRequest request)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();

        var previous = booking.Status;
        if (!StateMachines.CanTransition(previous, request.Status))
            return BadRequest(new { error = $"Invalid transition: {previous} -> {request.Status}" });

        booking.Status = request.Status;
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await AuditAsync("booking.force_status", "Booking", booking.Id, $"{previous}->{booking.Status}");

        return Ok(new { message = "Booking status updated." });
    }

    // ===== JOBS =====

    [HttpGet("jobs")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetJobs(
        [FromQuery] int? status, [FromQuery] int? trade, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(page, 1);

        var query = _db.JobRequests.Include(j => j.Customer).Include(j => j.Bids).AsQueryable();
        if (status.HasValue) query = query.Where(j => (int)j.Status == status.Value);
        if (trade.HasValue) query = query.Where(j => (int)j.TradeType == trade.Value);

        var total = await query.CountAsync();
        var jobs = await query.OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = jobs.Select(j => new
        {
            j.Id,
            CustomerName = j.Customer.FullName,
            TradeType = j.TradeType.ToString(),
            j.SubCategory,
            Status = j.Status.ToString(),
            j.Description, j.Budget, j.Address,
            BidCount = j.Bids.Count,
            j.CreatedAt
        });

        return Ok(new PaginatedResponse<object>
        {
            Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpDelete("jobs/{id:guid}")]
    public async Task<ActionResult> DeleteJob(Guid id)
    {
        var job = await _db.JobRequests.Include(j => j.Bids).FirstOrDefaultAsync(j => j.Id == id);
        if (job is null) return NotFound();

        _db.Bids.RemoveRange(job.Bids);
        job.IsDeleted = true;
        job.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await AuditAsync("job.delete", "JobRequest", job.Id);

        return NoContent();
    }

    // ===== REVIEWS =====

    [HttpGet("reviews")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetReviews(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(page, 1);

        var total = await _db.Reviews.CountAsync();
        var reviews = await _db.Reviews.Include(r => r.Reviewer).Include(r => r.Craftsman)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = reviews.Select(r => new
        {
            r.Id,
            ReviewerName = r.Reviewer.FullName,
            CraftsmanName = r.Craftsman.FullName,
            r.Rating, r.Comment, r.CreatedAt
        });

        return Ok(new PaginatedResponse<object>
        {
            Items = items.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpDelete("reviews/{id:guid}")]
    public async Task<ActionResult> DeleteReview(Guid id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        review.IsDeleted = true;
        review.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await AuditAsync("review.delete", "Review", review.Id);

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

        return Ok(new PaginatedResponse<AdminUserDto>
        {
            Items = users.Select(u => AdminUserMapper.ToDto(u, 0, 0, 0)).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpPost("users/{id:guid}/verify-decision")]
    public async Task<ActionResult> VerifyDecision(Guid id, [FromBody] VerifyDecisionRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        if (request.Approved)
        {
            user.VerificationStatus = VerificationStatus.Approved;
            user.IsVerified = true;
            user.VerificationDeniedReason = null;
            await _db.SaveChangesAsync();

            // M11: flag as platform/system message so the frontend renders it
            // with distinct styling and hides the reply input — users shouldn't
            // think they're DMing an admin about verification outcomes.
            var approvalMsg = await _messageService.SendMessageAsync(adminId, id,
                "✅ თქვენი ვერიფიკაცია დამტკიცებულია! / Your verification has been approved! You now have a verified badge on your profile.",
                isSystem: true);
            await _hubContext.Clients.User(id.ToString()).SendAsync("ReceiveMessage", approvalMsg);
        }
        else
        {
            user.VerificationStatus = VerificationStatus.Denied;
            user.IsVerified = false;
            user.VerificationDeniedReason = request.Reason;
            await _db.SaveChangesAsync();

            var reason = !string.IsNullOrEmpty(request.Reason) ? request.Reason : "No reason provided";
            var denialMsg = await _messageService.SendMessageAsync(adminId, id,
                $"❌ თქვენი ვერიფიკაცია უარყოფილია. / Your verification has been denied.\n\nმიზეზი / Reason: {reason}\n\nგთხოვთ ატვირთოთ ახალი დოკუმენტი. / Please upload a new document.",
                isSystem: true);
            await _hubContext.Clients.User(id.ToString()).SendAsync("ReceiveMessage", denialMsg);
        }

        await AuditAsync(
            request.Approved ? "verification.approve" : "verification.deny",
            "User", id,
            request.Approved ? null : request.Reason);

        return Ok(new { message = "Verification decision saved." });
    }

    // ===== AUDIT LOG =====

    [HttpGet("audit")]
    public async Task<ActionResult<PaginatedResponse<object>>> GetAudit(
        [FromQuery] string? action,
        [FromQuery] string? targetType,
        [FromQuery] Guid? adminId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = _db.AdminActions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(a => a.Action == action);
        if (!string.IsNullOrWhiteSpace(targetType)) query = query.Where(a => a.TargetType == targetType);
        if (adminId.HasValue) query = query.Where(a => a.AdminId == adminId.Value);

        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new { a.Id, a.AdminId, a.AdminEmail, a.Action, a.TargetType, a.TargetId, a.Details, a.Ip, a.CreatedAt })
            .ToListAsync();

        return Ok(new PaginatedResponse<object>
        {
            Items = rows.Cast<object>().ToList(), TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    // ===== CREDITS =====

    /// <summary>Grant credits to a craftsman (for promotions, refunds, onboarding).</summary>
    [HttpPost("credits/grant")]
    public async Task<IActionResult> GrantCredits([FromBody] Models.DTOs.Credits.AdminGrantCreditsRequest request, CancellationToken ct)
    {
        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try
        {
            var result = await _creditService.AdminGrantCreditsAsync(adminId, request, ct);
            await AuditAsync("GrantCredits", "CreditBalance", request.CraftsmanId,
                $"Granted {request.Credits} credits. Reason: {request.Reason ?? "N/A"}");
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>List all craftsmen credit balances (paged).</summary>
    [HttpGet("credits")]
    public async Task<IActionResult> GetAllCreditBalances(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.CreditBalances
            .Include(cb => cb.Craftsman)
            .OrderByDescending(cb => cb.UpdatedAt);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(cb => new
            {
                cb.CraftsmanId,
                CraftsmanName = cb.Craftsman != null
                    ? cb.Craftsman.FirstName + " " + cb.Craftsman.LastName
                    : "Unknown",
                cb.Balance,
                cb.UpdatedAt
            })
            .ToListAsync(ct);

        return Ok(new { items, totalCount = total, page, pageSize });
    }

    // ===== HELPERS =====

    private async Task AuditAsync(string action, string targetType, Guid? targetId = null, string? details = null)
    {
        var adminId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var g) ? g : Guid.Empty;
        var adminEmail = User.FindFirstValue(ClaimTypes.Email)
                         ?? User.FindFirstValue(ClaimTypes.Name)
                         ?? string.Empty;
        var ip = HttpContext?.Connection?.RemoteIpAddress?.ToString();

        await _audit.LogAsync(adminId, adminEmail, action, targetType, targetId, details, ip);
    }
}
