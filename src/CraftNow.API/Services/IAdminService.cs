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
}
