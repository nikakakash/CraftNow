namespace CraftNow.API.Models.Entities;

public enum QuoteStatus { Draft = 1, Sent = 2, Accepted = 3, Rejected = 4, Expired = 5 }

/// <summary>
/// Itemized quote the craftsman can send to a customer before high-ticket
/// work. Once accepted, a PDF invoice/receipt can be generated via
/// QuestPDF (offline, no external services) — see InvoiceService.
/// </summary>
public class Quote
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? BookingId { get; set; }
    public Booking? Booking { get; set; }

    public Guid CraftsmanId { get; set; }
    public ApplicationUser? Craftsman { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public string Currency { get; set; } = "GEL";
    public decimal Total { get; set; }

    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    public ICollection<QuoteLineItem> LineItems { get; set; } = [];
}

public class QuoteLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid QuoteId { get; set; }
    public Quote? Quote { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; } = 1;
    public decimal Total { get; set; }
}
