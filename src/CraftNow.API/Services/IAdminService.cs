using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Admin;

namespace CraftNow.API.Services;

/// <summary>
/// Read-mostly queries used by the admin panel. Keeps the controller thin and
/// makes analytics / stats reusable from CLI tools, scheduled jobs, etc. Write-side
/// admin operations (ban, verify, delete) remain on the controller because they
/// compose with SignalR notifications and middleware invalidation.
/// </summary>
public interface IAdminService
{
    Task<AnalyticsDto> GetAnalyticsAsync(int days, CancellationToken ct = default);
    Task<CustomerCrmDto?> GetCustomerCrmAsync(Guid userId, CancellationToken ct = default);
    Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default);
    Task<PaginatedResponse<AdminUserDto>> GetUsersAsync(
        string? role, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<AdminUserDto?> GetUserByIdAsync(Guid id, CancellationToken ct = default);
    Task<PaginatedResponse<AdminBookingDto>> GetBookingsAsync(
        int? status, string? search, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default);
    Task<PaginatedResponse<AdminJobDto>> GetJobsAsync(
        int? status, int? trade, string? search, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default);
    Task<PaginatedResponse<AdminReviewDto>> GetReviewsAsync(
        string? search, int? minRating, string? sortBy, string? sortDir,
        DateTime? dateFrom, DateTime? dateTo, int page, int pageSize, CancellationToken ct = default);
    Task<PaginatedResponse<AdminAuditEntryDto>> GetAuditAsync(
        string? action, string? targetType, Guid? adminId, int page, int pageSize, CancellationToken ct = default);
    Task<PaginatedResponse<AdminCreditBalanceDto>> GetCreditBalancesAsync(
        int page, int pageSize, CancellationToken ct = default);
}
