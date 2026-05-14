using CraftNow.API.Models.DTOs.Craftsman;

namespace CraftNow.API.Services;

public interface IFavoriteService
{
    Task<bool> ToggleFavoriteAsync(Guid userId, Guid craftsmanId, CancellationToken ct = default);
    Task<List<CraftsmanProfileDto>> GetFavoritesAsync(Guid userId, CancellationToken ct = default);
    Task<bool> IsFavoritedAsync(Guid userId, Guid craftsmanId, CancellationToken ct = default);
}
