using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IJobRequestService
{
    Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request, CancellationToken ct = default);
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
        bool viewerIsAdmin = false,
        CancellationToken ct = default);
    Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id, Guid? viewerId = null, bool viewerIsAdmin = false, CancellationToken ct = default);
    Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request, CancellationToken ct = default);
    /// <summary>Client sends an offer to one selected applicant (only one outstanding at a time).</summary>
    Task<JobRequestDto> SendOfferAsync(Guid jobRequestId, Guid bidId, Guid customerId, CancellationToken ct = default);
    /// <summary>Craftsman accepts (coins charged, contact revealed) or declines the client's offer.</summary>
    Task<JobRequestDto> RespondToOfferAsync(Guid jobRequestId, Guid bidId, Guid craftsmanId, bool accept, CancellationToken ct = default);
    Task<PaginatedResponse<JobRequestDto>> GetJobRequestsForUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<JobRequestDto> CompleteJobRequestAsync(Guid jobRequestId, Guid customerId, CancellationToken ct = default);
    Task DeleteJobRequestAsync(Guid jobRequestId, Guid customerId, CancellationToken ct = default);
}
