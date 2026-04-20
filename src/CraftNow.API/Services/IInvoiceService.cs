namespace CraftNow.API.Services;

public interface IInvoiceService
{
    /// <summary>
    /// Render a quote as a PDF invoice. Returns raw bytes — the controller
    /// streams them with Content-Type: application/pdf.
    /// </summary>
    Task<byte[]> RenderQuotePdfAsync(Guid quoteId, Guid requestingUserId, CancellationToken ct = default);
}
