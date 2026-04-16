using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<JobRequest> JobRequests => Set<JobRequest>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ApplicationUser
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FirstName).HasMaxLength(100);
            e.Property(u => u.LastName).HasMaxLength(100);
            e.Property(u => u.City).HasMaxLength(100);
            e.Property(u => u.Bio).HasMaxLength(1000);
            e.Property(u => u.ProfilePhotoUrl).HasMaxLength(500);
            e.Property(u => u.AvailabilityNote).HasMaxLength(500);
            e.Property(u => u.Trades)
                .HasConversion(
                    v => string.Join(',', v.Select(t => (int)t)),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                          .Select(s => (TradeType)int.Parse(s)).ToList()
                );
            e.Property(u => u.PortfolioUrls)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                );
            e.Property(u => u.VerificationDocumentUrl).HasMaxLength(500);
            e.Property(u => u.VerificationDeniedReason).HasMaxLength(1000);
            e.Property(u => u.AvailabilityScheduleJson).HasMaxLength(2000);
        });

        // Booking
        builder.Entity<Booking>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Description).HasMaxLength(2000);

            e.Property(b => b.Address).HasMaxLength(500);
            e.Property(b => b.ContactPhone).HasMaxLength(20);
            e.Property(b => b.ImageUrls)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                );

            e.HasOne(b => b.Customer)
                .WithMany(u => u.CustomerBookings)
                .HasForeignKey(b => b.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(b => b.Craftsman)
                .WithMany(u => u.CraftsmanBookings)
                .HasForeignKey(b => b.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // JobRequest
        builder.Entity<JobRequest>(e =>
        {
            e.HasKey(j => j.Id);
            e.Property(j => j.Description).HasMaxLength(2000);
            e.Property(j => j.SubCategory).HasMaxLength(200);
            e.Property(j => j.Budget).HasColumnType("decimal(18,2)");

            e.Property(j => j.Address).HasMaxLength(500);
            e.Property(j => j.ContactPhone).HasMaxLength(20);
            e.Property(j => j.ImageUrls)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                );

            e.HasOne(j => j.Customer)
                .WithMany(u => u.JobRequests)
                .HasForeignKey(j => j.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Bid
        builder.Entity<Bid>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Price).HasColumnType("decimal(18,2)");
            e.Property(b => b.Message).HasMaxLength(1000);

            e.HasOne(b => b.JobRequest)
                .WithMany(j => j.Bids)
                .HasForeignKey(b => b.JobRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(b => b.Craftsman)
                .WithMany(u => u.Bids)
                .HasForeignKey(b => b.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Review
        builder.Entity<Review>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Comment).HasMaxLength(2000);
            e.Property(r => r.Rating).IsRequired();

            e.HasOne(r => r.Reviewer)
                .WithMany(u => u.ReviewsGiven)
                .HasForeignKey(r => r.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Craftsman)
                .WithMany(u => u.ReviewsReceived)
                .HasForeignKey(r => r.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Booking)
                .WithOne(b => b.Review)
                .HasForeignKey<Review>(r => r.BookingId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(r => r.JobRequest)
                .WithOne(j => j.Review)
                .HasForeignKey<Review>(r => r.JobRequestId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Favorite
        builder.Entity<Favorite>(e =>
        {
            e.HasKey(f => f.Id);
            e.HasIndex(f => new { f.UserId, f.CraftsmanId }).IsUnique();
            e.HasOne(f => f.User).WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Craftsman).WithMany().HasForeignKey(f => f.CraftsmanId).OnDelete(DeleteBehavior.Restrict);
        });

        // Conversation
        builder.Entity<Conversation>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasIndex(c => new { c.User1Id, c.User2Id }).IsUnique();
            e.HasOne(c => c.User1).WithMany().HasForeignKey(c => c.User1Id).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.User2).WithMany().HasForeignKey(c => c.User2Id).OnDelete(DeleteBehavior.Restrict);
        });

        // Message
        builder.Entity<Message>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Content).HasMaxLength(2000);
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => m.ConversationId);
            e.HasIndex(m => new { m.ConversationId, m.CreatedAt });
        });
    }
}
