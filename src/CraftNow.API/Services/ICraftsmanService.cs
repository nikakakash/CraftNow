using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface ICraftsmanService
{
    Task<PaginatedResponse<CraftsmanProfileDto>> GetCraftsmenAsync(TradeType? trade = null, string? search = null, int page = 1, int pageSize = 20);
    Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id);
}
