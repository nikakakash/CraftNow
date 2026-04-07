using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface IJobRequestService
{
    Task<JobRequestDto> CreateJobRequestAsync(Guid customerId, CreateJobRequestDto request);
    Task<List<JobRequestDto>> GetOpenJobRequestsAsync(TradeType? trade = null);
    Task<JobRequestDto?> GetJobRequestByIdAsync(Guid id);
    Task<JobRequestDto> CreateBidAsync(Guid jobRequestId, Guid craftsmanId, CreateBidRequest request);
    Task<JobRequestDto> AcceptBidAsync(Guid jobRequestId, Guid bidId, Guid customerId);
}
