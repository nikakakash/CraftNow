namespace CraftNow.API.Models.DTOs.Admin;

public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalCraftsmen { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalBookings { get; set; }
    public int TotalJobs { get; set; }
    public int TotalReviews { get; set; }
    public int TotalBids { get; set; }
    public int PendingBookings { get; set; }
    public int OpenJobs { get; set; }
    public int CompletedBookings { get; set; }
    public int CompletedJobs { get; set; }
    public Dictionary<string, int> BookingsByStatus { get; set; } = new();
    public Dictionary<string, int> JobsByTrade { get; set; } = new();
    public List<AdminUserDto> RecentUsers { get; set; } = [];
}
