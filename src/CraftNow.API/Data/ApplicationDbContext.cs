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
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminAction> AdminActions => Set<AdminAction>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PayoutRequest> PayoutRequests => Set<PayoutRequest>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
    public DbSet<CraftsmanAvailability> CraftsmanAvailabilities => Set<CraftsmanAvailability>();
    public DbSet<CraftsmanTimeOff> CraftsmanTimeOffs => Set<CraftsmanTimeOff>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteLineItem> QuoteLineItems => Set<QuoteLineItem>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<CreditBalance> CreditBalances => Set<CreditBalance>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<CreditPurchase> CreditPurchases => Set<CreditPurchase>();
    public DbSet<JobUnlock> JobUnlocks => Set<JobUnlock>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ApplicationUser ---------------------------------------------------
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FirstName).HasMaxLength(100);
            e.Property(u => u.LastName).HasMaxLength(100);
            e.Property(u => u.City).HasMaxLength(100);
            e.Property(u => u.Bio).HasMaxLength(1000);
            e.Property(u => u.ProfilePhotoUrl).HasMaxLength(500);
            e.Property(u => u.AvailabilityNote).HasMaxLength(500);

            // Stored as native Postgres int[]; supports .Contains → = ANY(...) and GIN index.
            e.Property(u => u.TradeIds).HasColumnType("integer[]");

            e.Property(u => u.PortfolioUrls)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                )
                .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                    (a, b) => (a ?? new()).SequenceEqual(b ?? new()),
                    v => v == null ? 0 : v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    v => v.ToList()));

            e.Property(u => u.VerificationDocumentUrl).HasMaxLength(500);
            e.Property(u => u.VerificationDeniedReason).HasMaxLength(1000);
            e.Property(u => u.AvailabilityScheduleJson).HasMaxLength(2000);

            e.HasQueryFilter(u => !u.IsDeleted);

            // Partial index on craftsmen for the browse-craftsmen query.
            e.HasIndex(u => new { u.Role, u.IsDeleted }).HasDatabaseName("IX_AspNetUsers_Role_IsDeleted");

            // GIN index on trade IDs for fast array-containment queries.
            e.HasIndex(u => u.TradeIds)
                .HasMethod("gin")
                .HasDatabaseName("IX_AspNetUsers_TradeIds_Gin");

            // Unique phone number — soft-delete aware, NULL-safe. Mirrors the
            // IX_AspNetUsers_NormalizedEmail_Unique pattern for emails.
            e.HasIndex(u => u.PhoneNumber)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false AND \"PhoneNumber\" IS NOT NULL")
                .HasDatabaseName("IX_AspNetUsers_PhoneNumber_Unique");
        });

        // Booking -----------------------------------------------------------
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
                )
                .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                    (a, b) => (a ?? new()).SequenceEqual(b ?? new()),
                    v => v == null ? 0 : v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    v => v.ToList()));

            // Postgres `xmin` system column as concurrency token. Npgsql updates it automatically on every write.
            e.Property(b => b.RowVersion)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();

            e.HasOne(b => b.Customer)
                .WithMany(u => u.CustomerBookings)
                .HasForeignKey(b => b.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(b => b.Craftsman)
                .WithMany(u => u.CraftsmanBookings)
                .HasForeignKey(b => b.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(b => !b.IsDeleted);

            e.HasIndex(b => new { b.CraftsmanId, b.Status });
            e.HasIndex(b => new { b.CustomerId, b.Status });
        });

        // JobRequest --------------------------------------------------------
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
                )
                .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                    (a, b) => (a ?? new()).SequenceEqual(b ?? new()),
                    v => v == null ? 0 : v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    v => v.ToList()));

            e.HasOne(j => j.Customer)
                .WithMany(u => u.JobRequests)
                .HasForeignKey(j => j.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(j => !j.IsDeleted);

            e.HasIndex(j => new { j.Status, j.CreatedAt });
            e.HasIndex(j => j.CustomerId);
        });

        // Bid ---------------------------------------------------------------
        builder.Entity<Bid>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Price).HasColumnType("decimal(18,2)");
            e.Property(b => b.Message).HasMaxLength(1000);

            e.Property(b => b.RowVersion)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();

            e.HasOne(b => b.JobRequest)
                .WithMany(j => j.Bids)
                .HasForeignKey(b => b.JobRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(b => b.Craftsman)
                .WithMany(u => u.Bids)
                .HasForeignKey(b => b.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(b => new { b.JobRequestId, b.Status });

            // Prevent duplicate bids: one bid per craftsman per job.
            e.HasIndex(b => new { b.JobRequestId, b.CraftsmanId }).IsUnique();
        });

        // Review ------------------------------------------------------------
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

            e.HasQueryFilter(r => !r.IsDeleted);

            e.HasIndex(r => r.CraftsmanId);

            // Prevent duplicate reviews: one review per reviewer per booking/job.
            e.HasIndex(r => new { r.ReviewerId, r.CraftsmanId, r.BookingId })
                .IsUnique()
                .HasFilter("\"BookingId\" IS NOT NULL");
            e.HasIndex(r => new { r.ReviewerId, r.CraftsmanId, r.JobRequestId })
                .IsUnique()
                .HasFilter("\"JobRequestId\" IS NOT NULL");
        });

        // Favorite ----------------------------------------------------------
        builder.Entity<Favorite>(e =>
        {
            e.HasKey(f => f.Id);
            e.HasIndex(f => new { f.UserId, f.CraftsmanId }).IsUnique();
            e.HasOne(f => f.User).WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Craftsman).WithMany().HasForeignKey(f => f.CraftsmanId).OnDelete(DeleteBehavior.Restrict);
        });

        // Conversation ------------------------------------------------------
        builder.Entity<Conversation>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasIndex(c => new { c.User1Id, c.User2Id }).IsUnique();
            e.HasOne(c => c.User1).WithMany().HasForeignKey(c => c.User1Id).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.User2).WithMany().HasForeignKey(c => c.User2Id).OnDelete(DeleteBehavior.Restrict);
        });

        // Message -----------------------------------------------------------
        builder.Entity<Message>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Content).HasMaxLength(2000);
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => m.ConversationId);
            e.HasIndex(m => new { m.ConversationId, m.CreatedAt });
        });

        // RefreshToken ------------------------------------------------------
        builder.Entity<RefreshToken>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            e.Property(t => t.ReplacedByTokenHash).HasMaxLength(128);
            e.Property(t => t.CreatedByIp).HasMaxLength(64);
            e.Property(t => t.UserAgent).HasMaxLength(256);

            e.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.UserId);
            e.HasIndex(t => t.ExpiresAt);
        });

        // AdminAction ------------------------------------------------------
        builder.Entity<AdminAction>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.AdminEmail).HasMaxLength(256);
            e.Property(a => a.Action).HasMaxLength(64).IsRequired();
            e.Property(a => a.TargetType).HasMaxLength(64).IsRequired();
            e.Property(a => a.Details).HasMaxLength(2000);
            e.Property(a => a.Ip).HasMaxLength(64);

            e.HasIndex(a => a.CreatedAt);
            e.HasIndex(a => a.AdminId);
            e.HasIndex(a => new { a.TargetType, a.TargetId });
        });

        // Notification -----------------------------------------------------
        builder.Entity<Notification>(e =>
        {
            e.HasKey(n => n.Id);
            e.Property(n => n.Type).HasMaxLength(64).IsRequired();
            e.Property(n => n.Title).HasMaxLength(200).IsRequired();
            e.Property(n => n.Body).HasMaxLength(1000);
            e.Property(n => n.Link).HasMaxLength(500);
            e.Property(n => n.MetadataJson).HasMaxLength(4000);

            e.HasOne(n => n.User)
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(n => new { n.UserId, n.CreatedAt });
            e.HasIndex(n => new { n.UserId, n.IsRead });
        });

        // Payment / PayoutRequest / RefundRequest -------------------------
        builder.Entity<Payment>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Currency).HasMaxLength(3);
            e.Property(p => p.Provider).HasMaxLength(32);
            e.Property(p => p.ExternalId).HasMaxLength(128);
            e.Property(p => p.CheckoutUrl).HasMaxLength(1000);
            e.Property(p => p.ErrorMessage).HasMaxLength(1000);

            e.HasOne(p => p.Booking)
                .WithMany()
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(p => p.BookingId);
            e.HasIndex(p => new { p.Provider, p.ExternalId });
            e.HasIndex(p => p.Status);
        });

        builder.Entity<PayoutRequest>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Currency).HasMaxLength(3);
            e.Property(p => p.BankAccount).HasMaxLength(64);
            e.Property(p => p.Notes).HasMaxLength(1000);

            e.HasOne(p => p.Craftsman)
                .WithMany()
                .HasForeignKey(p => p.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(p => new { p.CraftsmanId, p.Status });
        });

        builder.Entity<RefundRequest>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Amount).HasColumnType("decimal(18,2)");
            e.Property(r => r.Reason).HasMaxLength(1000);
            e.Property(r => r.ExternalId).HasMaxLength(128);

            e.HasOne(r => r.Payment)
                .WithMany()
                .HasForeignKey(r => r.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(r => r.PaymentId);
            e.HasIndex(r => r.Status);
        });

        // Availability -----------------------------------------------------
        builder.Entity<CraftsmanAvailability>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasOne(a => a.Craftsman)
                .WithMany()
                .HasForeignKey(a => a.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.CraftsmanId, a.DayOfWeek });
        });

        builder.Entity<CraftsmanTimeOff>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Reason).HasMaxLength(200);
            e.HasOne(t => t.Craftsman)
                .WithMany()
                .HasForeignKey(t => t.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(t => new { t.CraftsmanId, t.StartsAt, t.EndsAt });
        });

        // Quote ------------------------------------------------------------
        builder.Entity<Quote>(e =>
        {
            e.HasKey(q => q.Id);
            e.Property(q => q.Title).HasMaxLength(200);
            e.Property(q => q.Notes).HasMaxLength(2000);
            e.Property(q => q.Currency).HasMaxLength(3);
            e.Property(q => q.Total).HasColumnType("decimal(18,2)");

            e.HasOne(q => q.Booking)
                .WithMany()
                .HasForeignKey(q => q.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(q => q.Craftsman)
                .WithMany()
                .HasForeignKey(q => q.CraftsmanId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(q => q.BookingId);
            e.HasIndex(q => new { q.CraftsmanId, q.Status });
        });

        builder.Entity<QuoteLineItem>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Description).HasMaxLength(500);
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(l => l.Total).HasColumnType("decimal(18,2)");

            e.HasOne(l => l.Quote)
                .WithMany(q => q.LineItems)
                .HasForeignKey(l => l.QuoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Referral ---------------------------------------------------------
        builder.Entity<Referral>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Code).HasMaxLength(16).IsRequired();
            e.Property(r => r.RewardAmount).HasColumnType("decimal(18,2)");
            e.Property(r => r.Currency).HasMaxLength(3);

            e.HasOne(r => r.Owner)
                .WithMany()
                .HasForeignKey(r => r.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.RedeemedBy)
                .WithMany()
                .HasForeignKey(r => r.RedeemedById)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(r => r.Code).IsUnique();
            e.HasIndex(r => r.OwnerId);
        });

        // CreditBalance ----------------------------------------------------
        builder.Entity<CreditBalance>(e =>
        {
            e.HasKey(cb => cb.Id);
            e.HasOne(cb => cb.Craftsman)
                .WithMany()
                .HasForeignKey(cb => cb.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(cb => cb.CraftsmanId).IsUnique();
        });

        // CreditTransaction ------------------------------------------------
        builder.Entity<CreditTransaction>(e =>
        {
            e.HasKey(ct => ct.Id);
            e.Property(ct => ct.ReferenceId).HasMaxLength(128);
            e.Property(ct => ct.Description).HasMaxLength(500);
            e.HasOne(ct => ct.Craftsman)
                .WithMany()
                .HasForeignKey(ct => ct.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(ct => new { ct.CraftsmanId, ct.CreatedAt });
        });

        // CreditPurchase ---------------------------------------------------
        builder.Entity<CreditPurchase>(e =>
        {
            e.HasKey(cp => cp.Id);
            e.Property(cp => cp.AmountGel).HasColumnType("decimal(18,2)");
            e.Property(cp => cp.Currency).HasMaxLength(3);
            e.Property(cp => cp.ExternalPaymentId).HasMaxLength(128);
            e.Property(cp => cp.CheckoutUrl).HasMaxLength(1000);
            e.HasOne(cp => cp.Craftsman)
                .WithMany()
                .HasForeignKey(cp => cp.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(cp => cp.ExternalPaymentId);
            e.HasIndex(cp => new { cp.CraftsmanId, cp.Status });
        });

        // JobUnlock --------------------------------------------------------
        builder.Entity<JobUnlock>(e =>
        {
            e.HasKey(ju => ju.Id);
            e.HasOne(ju => ju.Craftsman)
                .WithMany()
                .HasForeignKey(ju => ju.CraftsmanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ju => ju.JobRequest)
                .WithMany()
                .HasForeignKey(ju => ju.JobRequestId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(ju => new { ju.CraftsmanId, ju.JobRequestId }).IsUnique();
        });
    }
}
