using CraftNow.API.Models.DTOs.Craftsman;

namespace CraftNow.API.Services;

public interface IFavoriteService
{
    Task<bool> ToggleFavoriteAsync(Guid userId, Guid craftsmanId);
    Task<List<CraftsmanProfileDto>> GetFavoritesAsync(Guid userId);
    Task<bool> IsFavoritedAsync(Guid userId, Guid craftsmanId);
}
