namespace CraftNow.API.Models.DTOs.Admin;

public class AnalyticsDto
{
    public int Days { get; set; } = 30;
    public List<DailyCount> BookingsPerDay { get; set; } = [];
    public List<DailyCount> JobsPerDay { get; set; } = [];
    public List<DailyCount> SignupsPerDay { get; set; } = [];
    public List<TopCraftsmanDto> TopCraftsmen { get; set; } = [];
    public List<TradeCountDto> BookingsByTrade { get; set; } = [];
    public decimal GrossBookingValue { get; set; }
    public decimal GrossPaidValue { get; set; }
    public int PendingPayments { get; set; }
    public int PaidPayments { get; set; }
}

public class DailyCount
{
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}

public class TopCraftsmanDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int CompletedBookings { get; set; }
    public int OpenBookings { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class TradeCountDto
{
    public int TradeId { get; set; }
    public string TradeName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CustomerCrmDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastBookingAt { get; set; }
    public int TotalBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int TotalJobRequests { get; set; }
    public int ReviewsLeft { get; set; }
    public decimal LifetimeSpend { get; set; }
    public string Currency { get; set; } = "GEL";
}
