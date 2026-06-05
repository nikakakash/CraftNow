using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Tests.Helpers;

public static class TestDataSeeder
{
    public static ApplicationUser CreateCustomer(Guid? id = null, string firstName = "Test", string lastName = "Customer")
    {
        return new ApplicationUser
        {
            Id = id ?? Guid.NewGuid(),
            UserName = "+995591123456",
            PhoneNumber = "+995591123456",
            FirstName = firstName,
            LastName = lastName,
            Role = UserRole.Customer,
            City = "თბილისი",
            Trades = [],
            NormalizedUserName = "+995591123456",
            SecurityStamp = Guid.NewGuid().ToString()
        };
    }

    public static ApplicationUser CreateCraftsman(
        Guid? id = null,
        List<TradeType>? trades = null,
        string firstName = "Test",
        string lastName = "Craftsman",
        string phone = "+995592654321")
    {
        return new ApplicationUser
        {
            Id = id ?? Guid.NewGuid(),
            UserName = phone,
            PhoneNumber = phone,
            FirstName = firstName,
            LastName = lastName,
            Role = UserRole.Craftsman,
            City = "თბილისი",
            Trades = trades ?? [TradeType.Plumber],
            Bio = "Experienced craftsman",
            IsAvailable = true,
            IsVerified = true,
            VerificationStatus = VerificationStatus.Approved,
            NormalizedUserName = phone,
            SecurityStamp = Guid.NewGuid().ToString()
        };
    }

    public static Booking CreateBooking(
        Guid customerId,
        Guid craftsmanId,
        Guid? id = null,
        BookingStatus status = BookingStatus.Pending)
    {
        return new Booking
        {
            Id = id ?? Guid.NewGuid(),
            CustomerId = customerId,
            CraftsmanId = craftsmanId,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3),
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static JobRequest CreateJobRequest(
        Guid customerId,
        Guid? id = null,
        JobRequestStatus status = JobRequestStatus.Open,
        TradeType trade = TradeType.Plumber)
    {
        return new JobRequest
        {
            Id = id ?? Guid.NewGuid(),
            CustomerId = customerId,
            TradeType = trade,
            Description = "Need a plumber",
            Budget = 100m,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static Bid CreateBid(
        Guid jobRequestId,
        Guid craftsmanId,
        Guid? id = null,
        BidStatus status = BidStatus.Pending)
    {
        return new Bid
        {
            Id = id ?? Guid.NewGuid(),
            JobRequestId = jobRequestId,
            CraftsmanId = craftsmanId,
            Price = 150m,
            Message = "I can do this job",
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
    }

    public static Review CreateReview(
        Guid reviewerId,
        Guid craftsmanId,
        int rating = 5,
        Guid? id = null)
    {
        return new Review
        {
            Id = id ?? Guid.NewGuid(),
            ReviewerId = reviewerId,
            CraftsmanId = craftsmanId,
            Rating = rating,
            Comment = "Great work!",
            CreatedAt = DateTime.UtcNow
        };
    }
}
