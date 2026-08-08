using CraftNow.API.Models.DTOs.Quotes;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public interface IQuoteService
{
    Task<QuoteDto> CreateAsync(Guid craftsmanId, CreateQuoteRequest request, CancellationToken ct = default);
    Task<QuoteDto?> GetAsync(Guid quoteId, Guid requestingUserId, CancellationToken ct = default);
    Task<List<QuoteDto>> ListForCraftsmanAsync(Guid craftsmanId, int page = 1, int pageSize = 50, CancellationToken ct = default);
    Task<List<QuoteDto>> ListForCustomerAsync(Guid customerId, int page = 1, int pageSize = 50, CancellationToken ct = default);

    Task<QuoteDto> SendAsync(Guid quoteId, Guid craftsmanId, CancellationToken ct = default);
    Task<QuoteDto> SetStatusAsync(Guid quoteId, Guid requestingUserId, QuoteStatus newStatus, CancellationToken ct = default);
}
