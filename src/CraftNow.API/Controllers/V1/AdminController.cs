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
using CraftNow.API.Models;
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
    private readonly INotificationService _notifications;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAdminService adminService,
        IMessageService messageService,
        IHubContext<ChatHub> hubContext,
        IRefreshTokenService refreshTokens,
        IMemoryCache cache,
        IAuditLogger audit,
        ICreditService creditService,
        INotificationService notifications)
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
        _notifications = notifications;
    }

    // ===== READ-ONLY AGGREGATES =====

    [HttpGet("analytics")]
    public async Task<ActionResult<AnalyticsDto>> GetAnalytics([FromQuery] int days = 30, CancellationToken ct = default)
        => Ok(await _adminService.GetAnalyticsAsync(days, ct));

    [HttpGet("customers/{id:guid}/crm")]
    public async Task<ActionResult<CustomerCrmDto>> GetCustomerCrm(Guid id, CancellationToken ct = default)
    {
        var crm = await _adminService.GetCustomerCrmAsync(id, ct);
        return crm is null ? NotFound() : Ok(crm);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats(CancellationToken ct = default)
        => Ok(await _adminService.GetStatsAsync(ct));

    [HttpGet("users")]
    public async Task<ActionResult<PaginatedResponse<AdminUserDto>>> GetUsers(
        [FromQuery] string? role, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _adminService.GetUsersAsync(role, search, page, pageSize, ct));

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<AdminUserDto>> GetUser(Guid id, CancellationToken ct = default)
    {
        var user = await _adminService.GetUserByIdAsync(id, ct);
        return user is null ? NotFound() : Ok(user);
    }

    // ===== USER MUTATIONS =====

    [HttpPatch("users/{id:guid}")]
    public async Task<ActionResult> UpdateUser(Guid id, [FromBody] AdminUpdateUserRequest request, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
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

        await _db.SaveChangesAsync(ct);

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
                ? SystemMessages.VerificationApproved
                : SystemMessages.VerificationRevoked;
            var msg = await _messageService.SendMessageAsync(adminId, user.Id, sysMsg, isSystem: true);
            await _hubContext.Clients.User(user.Id.ToString()).SendAsync("ReceiveMessage", msg);
        }

        return Ok(new { message = "User updated." });
    }

    [HttpDelete("users/{id:guid}")]
    public async Task<ActionResult> DeleteUser(Guid id, CancellationToken ct)
    {
        if (id == Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))
            return BadRequest(new { error = "Cannot delete your own account." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound();

        var now = DateTime.UtcNow;

        await _db.Reviews.Where(r => r.ReviewerId == id || r.CraftsmanId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsDeleted, true).SetProperty(r => r.DeletedAt, now), ct);
        await _db.Bookings.Where(b => b.CustomerId == id || b.CraftsmanId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.IsDeleted, true).SetProperty(b => b.DeletedAt, now), ct);
        await _db.JobRequests.Where(j => j.CustomerId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.IsDeleted, true).SetProperty(j => j.DeletedAt, now), ct);

        _db.Bids.RemoveRange(_db.Bids.Where(b => b.CraftsmanId == id));
        _db.Favorites.RemoveRange(_db.Favorites.Where(f => f.UserId == id || f.CraftsmanId == id));

        user.IsDeleted = true;
        user.DeletedAt = now;

        await _db.SaveChangesAsync(ct);

        await _refreshTokens.RevokeAllForUserAsync(user.Id);
        BanEnforcementMiddleware.InvalidateUser(_cache, user.Id);
        await AuditAsync("user.soft_delete", "User", user.Id);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/purge")]
    public async Task<ActionResult> PurgeUser(Guid id, CancellationToken ct)
    {
        if (id == Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))
            return BadRequest(new { error = "Cannot purge your own account." });

        var user = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound();

        _db.Reviews.RemoveRange(_db.Reviews.IgnoreQueryFilters().Where(r => r.ReviewerId == id || r.CraftsmanId == id));
        _db.Bids.RemoveRange(_db.Bids.Where(b => b.CraftsmanId == id));
        _db.Bookings.RemoveRange(_db.Bookings.IgnoreQueryFilters().Where(b => b.CustomerId == id || b.CraftsmanId == id));
        _db.JobRequests.RemoveRange(_db.JobRequests.IgnoreQueryFilters().Where(j => j.CustomerId == id));
        _db.Favorites.RemoveRange(_db.Favorites.Where(f => f.UserId == id || f.CraftsmanId == id));
        _db.Users.Remove(user);

        await _db.SaveChangesAsync(ct);
        await AuditAsync("user.purge", "User", id);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/make-admin")]
    public async Task<ActionResult> MakeAdmin(Guid id, CancellationToken ct)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        await _userManager.AddToRoleAsync(user, "Admin");
        await AuditAsync("user.make_admin", "User", id);

        return Ok(new { message = "User promoted to admin." });
    }

    // ===== BOOKINGS =====

    [HttpGet("bookings")]
    public async Task<ActionResult<PaginatedResponse<AdminBookingDto>>> GetBookings(
        [FromQuery] int? status, [FromQuery] string? search,
        [FromQuery] string? sortBy, [FromQuery] string? sortDir,
        [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _adminService.GetBookingsAsync(status, search, sortBy, sortDir, dateFrom, dateTo, page, pageSize, ct));

    [HttpPatch("bookings/{id:guid}/status")]
    public async Task<ActionResult> UpdateBookingStatus(Guid id, [FromBody] UpdateBookingStatusRequest request, CancellationToken ct)
    {
        var booking = await _db.Bookings.FindAsync([id], ct);
        if (booking is null) return NotFound();

        var previous = booking.Status;
        if (!StateMachines.CanTransition(previous, request.Status))
            return BadRequest(new { error = $"Invalid transition: {previous} -> {request.Status}" });

        booking.Status = request.Status;
        booking.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        await AuditAsync("booking.force_status", "Booking", booking.Id, $"{previous}->{booking.Status}");

        return Ok(new { message = "Booking status updated." });
    }

    // ===== JOBS =====

    [HttpGet("jobs")]
    public async Task<ActionResult<PaginatedResponse<AdminJobDto>>> GetJobs(
        [FromQuery] int? status, [FromQuery] int? trade, [FromQuery] string? search,
        [FromQuery] string? sortBy, [FromQuery] string? sortDir,
        [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _adminService.GetJobsAsync(status, trade, search, sortBy, sortDir, dateFrom, dateTo, page, pageSize, ct));

    [HttpDelete("jobs/{id:guid}")]
    public async Task<ActionResult> DeleteJob(Guid id, CancellationToken ct)
    {
        var job = await _db.JobRequests.Include(j => j.Bids).FirstOrDefaultAsync(j => j.Id == id, ct);
        if (job is null) return NotFound();

        _db.Bids.RemoveRange(job.Bids);
        job.IsDeleted = true;
        job.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        await AuditAsync("job.delete", "JobRequest", job.Id);

        return NoContent();
    }

    // ===== REVIEWS =====

    [HttpGet("reviews")]
    public async Task<ActionResult<PaginatedResponse<AdminReviewDto>>> GetReviews(
        [FromQuery] string? search, [FromQuery] int? minRating,
        [FromQuery] string? sortBy, [FromQuery] string? sortDir,
        [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _adminService.GetReviewsAsync(search, minRating, sortBy, sortDir, dateFrom, dateTo, page, pageSize, ct));

    [HttpDelete("reviews/{id:guid}")]
    public async Task<ActionResult> DeleteReview(Guid id, CancellationToken ct)
    {
        var review = await _db.Reviews.FindAsync([id], ct);
        if (review is null) return NotFound();
        review.IsDeleted = true;
        review.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        await AuditAsync("review.delete", "Review", review.Id);

        return NoContent();
    }

    // ===== VERIFICATIONS =====

    [HttpGet("verifications")]
    public async Task<ActionResult<PaginatedResponse<AdminUserDto>>> GetPendingVerifications(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users
            .Where(u => u.VerificationStatus == VerificationStatus.Pending)
            .OrderBy(u => u.CreatedAt);

        var total = await query.CountAsync(ct);
        var users = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new PaginatedResponse<AdminUserDto>
        {
            Items = users.Select(u => AdminUserMapper.ToDto(u, 0, 0, 0)).ToList(),
            TotalCount = total, Page = page, PageSize = pageSize
        });
    }

    [HttpPost("users/{id:guid}/verify-decision")]
    public async Task<ActionResult> VerifyDecision(Guid id, [FromBody] VerifyDecisionRequest request, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound();

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        if (request.Approved)
        {
            user.VerificationStatus = VerificationStatus.Approved;
            user.IsVerified = true;
            user.VerificationDeniedReason = null;
            await _db.SaveChangesAsync(ct);

            // Rotate the SecurityStamp so the craftsman's current JWT (which still
            // contains verificationStatus=Pending) fails the ssv check on the next
            // API call. The 401 triggers a transparent token refresh that picks up
            // the new claims — the dashboard updates without a manual re-login.
            await _userManager.UpdateSecurityStampAsync(user);
            _cache.Remove($"user:stamp:{user.Id}");

            // Grant the signup bonus now that the craftsman is verified.
            // Idempotent — won't double-grant if called twice.
            try { await _creditService.GrantSignupCreditsAsync(id, ct); }
            catch (Exception ex)
            {
                // Log but don't fail the approval — the admin can manually grant later.
                HttpContext.RequestServices.GetRequiredService<ILogger<AdminController>>()
                    .LogError(ex, "Signup coin grant failed during verification approval for {UserId}", id);
            }

            // Notify the craftsman via both in-app (SignalR) and email.
            await _notifications.NotifyAsync(
                userId: id,
                type: "verification.approved",
                title: "Your profile has been verified!",
                // Deliberately amount-free: the grant is Credits:InitialGrant and has
                // already drifted from a hardcoded number once. The exact balance is
                // shown on the Credits tab.
                body: "Welcome to CraftNow! Your signing-bonus coins have been added to your balance.",
                link: "/dashboard",
                alsoEmail: true,
                emailSubject: "CraftNow — Your profile is verified!",
                ct: ct);

            var approvalMsg = await _messageService.SendMessageAsync(adminId, id,
                SystemMessages.VerificationApproved,
                isSystem: true);
            await _hubContext.Clients.User(id.ToString()).SendAsync("ReceiveMessage", approvalMsg);
        }
        else
        {
            user.VerificationStatus = VerificationStatus.Denied;
            user.IsVerified = false;
            user.VerificationDeniedReason = request.Reason;
            await _db.SaveChangesAsync(ct);

            // Same stamp rotation as approval — forces the craftsman's JWT to refresh
            // so the dashboard shows the Denied banner instead of stale Pending.
            await _userManager.UpdateSecurityStampAsync(user);
            _cache.Remove($"user:stamp:{user.Id}");

            var reason = !string.IsNullOrEmpty(request.Reason) ? request.Reason : "No reason provided";

            await _notifications.NotifyAsync(
                userId: id,
                type: "verification.denied",
                title: "Verification declined",
                body: reason,
                link: "/settings",
                alsoEmail: true,
                emailSubject: "CraftNow — Verification update",
                ct: ct);

            var denialMsg = await _messageService.SendMessageAsync(adminId, id,
                SystemMessages.VerificationDenied(reason),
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
    public async Task<ActionResult<PaginatedResponse<AdminAuditEntryDto>>> GetAudit(
        [FromQuery] string? action,
        [FromQuery] string? targetType,
        [FromQuery] Guid? adminId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
        => Ok(await _adminService.GetAuditAsync(action, targetType, adminId, page, pageSize, ct));

    // ===== CREDITS =====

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

    [HttpPost("credits/deduct")]
    public async Task<IActionResult> DeductCredits([FromBody] Models.DTOs.Credits.AdminDeductCreditsRequest request, CancellationToken ct)
    {
        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try
        {
            var result = await _creditService.AdminDeductCreditsAsync(adminId, request, ct);
            await AuditAsync("DeductCredits", "CreditBalance", request.CraftsmanId,
                $"Deducted {request.Credits} credits. Reason: {request.Reason ?? "N/A"}");
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("credits")]
    public async Task<ActionResult<PaginatedResponse<AdminCreditBalanceDto>>> GetAllCreditBalances(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
        => Ok(await _adminService.GetCreditBalancesAsync(page, pageSize, ct));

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
