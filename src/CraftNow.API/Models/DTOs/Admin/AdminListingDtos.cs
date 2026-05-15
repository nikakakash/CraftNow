namespace CraftNow.API.Models.DTOs.Admin;

public class AdminBookingDto
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CraftsmanName { get; set; } = string.Empty;
    public string TradeType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? PreferredDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Address { get; set; } = string.Empty;
}

public class AdminJobDto
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string TradeType { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Budget { get; set; }
    public string Address { get; set; } = string.Empty;
    public int BidCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminReviewDto
{
    public Guid Id { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public string CraftsmanName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminAuditEntryDto
{
    public Guid Id { get; set; }
    public Guid AdminId { get; set; }
    public string AdminEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public string? Details { get; set; }
    public string? Ip { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminCreditBalanceDto
{
    public Guid CraftsmanId { get; set; }
    public string CraftsmanName { get; set; } = string.Empty;
    public int Balance { get; set; }
    public DateTime UpdatedAt { get; set; }
}
