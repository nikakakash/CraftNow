using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AdminController(ApplicationDbContext db) => _db = db;

    [HttpGet("stats")]
    public async Task<ActionResult> GetStats()
    {
        var totalUsers = await _db.Users.CountAsync();
        var totalCraftsmen = await _db.Users.CountAsync(u => u.Role == UserRole.Craftsman);
        var totalCustomers = await _db.Users.CountAsync(u => u.Role == UserRole.Customer);
        var totalBookings = await _db.Bookings.CountAsync();
        var totalJobs = await _db.JobRequests.CountAsync();
        var totalReviews = await _db.Reviews.CountAsync();

        return Ok(new
        {
            totalUsers,
            totalCraftsmen,
            totalCustomers,
            totalBookings,
            totalJobs,
            totalReviews
        });
    }
}
