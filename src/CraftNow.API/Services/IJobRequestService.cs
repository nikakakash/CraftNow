using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IJobRequestService
{
    Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request);
    Task<PaginatedResponse<JobRequestDto>> GetOpenJobRequestsAsync(TradeType? trade = null, string? search = null, int page = 1, int pageSize = 20);
    Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id);
    Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request);
    Task<JobRequestDto> AcceptBidAsync(Guid jobRequestId, Guid bidId, Guid customerId);
    Task<List<JobRequestDto>> GetJobRequestsForUserAsync(Guid userId);
    Task<JobRequestDto> CompleteJobRequestAsync(Guid jobRequestId, Guid customerId);
    Task DeleteJobRequestAsync(Guid jobRequestId, Guid customerId);
}
