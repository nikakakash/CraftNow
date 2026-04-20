using System.Globalization;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CraftNow.API.Services;

public class InvoiceService : IInvoiceService
{
    private readonly ApplicationDbContext _db;

    public InvoiceService(ApplicationDbContext db)
    {
        _db = db;
        // Community license — free for companies with annual revenue < $1M USD.
        // Set once at runtime; idempotent.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> RenderQuotePdfAsync(Guid quoteId, Guid requestingUserId, CancellationToken ct = default)
    {
        var q = await _db.Quotes
            .Include(x => x.Craftsman)
            .Include(x => x.LineItems)
            .Include(x => x.Booking).ThenInclude(b => b!.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == quoteId, ct)
            ?? throw new KeyNotFoundException("Quote not found.");

        var isCraftsman = q.CraftsmanId == requestingUserId;
        var isCustomer = q.Booking?.CustomerId == requestingUserId;
        if (!isCraftsman && !isCustomer)
            throw new UnauthorizedAccessException();

        var culture = CultureInfo.GetCultureInfo("en-US");
        var pdf = Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Margin(36);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(t => t.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("CraftNow").FontSize(22).Bold();
                            c.Item().Text("craftnow.ge").FontColor(Colors.Grey.Medium);
                        });
                        row.ConstantItem(160).AlignRight().Column(c =>
                        {
                            c.Item().Text("QUOTE / INVOICE").FontSize(14).Bold();
                            c.Item().Text($"#{q.Id.ToString("N")[..8].ToUpper()}").FontColor(Colors.Grey.Medium);
                            c.Item().Text(q.CreatedAt.ToString("yyyy-MM-dd"));
                        });
                    });
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(14);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Craftsman").Bold();
                            c.Item().Text(q.Craftsman?.FullName ?? "—");
                            if (!string.IsNullOrWhiteSpace(q.Craftsman?.Email))
                                c.Item().Text(q.Craftsman.Email).FontColor(Colors.Grey.Darken1);
                            if (!string.IsNullOrWhiteSpace(q.Craftsman?.PhoneNumber))
                                c.Item().Text(q.Craftsman.PhoneNumber!).FontColor(Colors.Grey.Darken1);
                        });

                        if (q.Booking?.Customer is not null)
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("Customer").Bold();
                                c.Item().Text(q.Booking.Customer.FullName);
                                if (!string.IsNullOrWhiteSpace(q.Booking.Customer.Email))
                                    c.Item().Text(q.Booking.Customer.Email).FontColor(Colors.Grey.Darken1);
                            });
                        }
                    });

                    col.Item().Text(q.Title).FontSize(14).Bold();
                    if (!string.IsNullOrWhiteSpace(q.Notes))
                        col.Item().Text(q.Notes!).FontColor(Colors.Grey.Darken2);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(5);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                            cols.RelativeColumn(2);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Description").Bold();
                            h.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Qty").Bold();
                            h.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Unit").Bold();
                            h.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Total").Bold();
                        });

                        foreach (var li in q.LineItems)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(li.Description);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text(li.Quantity.ToString("0.##", culture));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text(li.UnitPrice.ToString("N2", culture));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text(li.Total.ToString("N2", culture));
                        }
                    });

                    col.Item().AlignRight().Text(text =>
                    {
                        text.Span("Total: ").Bold();
                        text.Span($"{q.Total.ToString("N2", culture)} {q.Currency}").FontSize(14).Bold();
                    });

                    if (q.ExpiresAt.HasValue)
                    {
                        col.Item().Text($"Valid until {q.ExpiresAt.Value:yyyy-MM-dd}")
                            .FontColor(Colors.Grey.Medium).FontSize(9);
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Generated by CraftNow • ").FontColor(Colors.Grey.Medium);
                    text.Span(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC")).FontColor(Colors.Grey.Medium);
                });
            });
        });

        using var ms = new MemoryStream();
        pdf.GeneratePdf(ms);
        return ms.ToArray();
    }
}
