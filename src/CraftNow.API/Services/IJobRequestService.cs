using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IJobRequestService
{
    Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request);
    /// <summary>
    /// Open jobs, optionally trade/search-filtered. If <paramref name="viewerLat"/> and
    /// <paramref name="viewerLng"/> are both provided, every job with coords gets a
    /// <c>DistanceKm</c> populated in the response DTO. Results remain sorted by
    /// <c>CreatedAt DESC</c>; distance sorting happens client-side so the server
    /// doesn't need a second query mode.
    /// </summary>
    Task<PaginatedResponse<JobRequestDto>> GetOpenJobRequestsAsync(
        TradeType? trade = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        double? viewerLat = null,
        double? viewerLng = null,
        Guid? viewerId = null,
        bool viewerIsAdmin = false);
    Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id, Guid? viewerId = null, bool viewerIsAdmin = false);
    Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request);
    Task<JobRequestDto> AcceptBidAsync(Guid jobRequestId, Guid bidId, Guid customerId);
    Task<List<JobRequestDto>> GetJobRequestsForUserAsync(Guid userId);
    Task<JobRequestDto> CompleteJobRequestAsync(Guid jobRequestId, Guid customerId);
    Task DeleteJobRequestAsync(Guid jobRequestId, Guid customerId);
}
