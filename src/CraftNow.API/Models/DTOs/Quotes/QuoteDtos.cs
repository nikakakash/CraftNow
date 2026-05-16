using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Models.DTOs.Quotes;

public class QuoteDto
{
    public Guid Id { get; set; }
    public Guid? BookingId { get; set; }
    public Guid CraftsmanId { get; set; }
    public string CraftsmanName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string Currency { get; set; } = "GEL";
    public decimal Total { get; set; }
    public QuoteStatus Status { get; set; }
    public string StatusText => Status.ToString();
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public List<QuoteLineItemDto> LineItems { get; set; } = [];
}

public class QuoteLineItemDto
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal Total { get; set; }
}

public class CreateQuoteRequest
{
    public Guid? BookingId { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "GEL";
    public DateTime? ExpiresAt { get; set; }

    [Required, MinLength(1), MaxLength(100)]
    public List<CreateQuoteLineItem> LineItems { get; set; } = [];
}

public class CreateQuoteLineItem
{
    [Required, MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal UnitPrice { get; set; }

    [Range(0.01, 10000)]
    public decimal Quantity { get; set; } = 1;
}
