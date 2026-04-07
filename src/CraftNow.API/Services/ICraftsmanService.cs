using CraftNow.API.Models.DTOs.Craftsman;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public interface ICraftsmanService
{
    Task<List<CraftsmanProfileDto>> GetCraftsmenAsync(TradeType? trade = null);
    Task<CraftsmanProfileDto?> GetCraftsmanByIdAsync(Guid id);
}
