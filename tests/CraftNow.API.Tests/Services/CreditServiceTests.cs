using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using CraftNow.API.Infrastructure.Payments;
using CraftNow.API.Models.DTOs.Credits;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class CreditServiceTests
{
    private static CreditService CreateSut(
        CraftNow.API.Data.ApplicationDbContext db,
        IPaymentGateway? gateway = null,
        INotificationService? notifications = null,
        bool freeStage = false)
    {
        gateway ??= new NoOpPaymentGateway();
        notifications ??= TestDoubles.NoOpNotifications();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Credits:FreeStage"] = freeStage.ToString()
            })
            .Build();
        return new CreditService(db, gateway, notifications, NullLogger<CreditService>.Instance, config);
    }

    // ── Balance ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetBalance_ReturnsZero_WhenNoCreditBalance()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.GetBalanceAsync(craftsman.Id);

        result.Balance.Should().Be(0);
    }

    [Fact]
    public async Task GetBalance_ReturnsExistingBalance()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 42 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.GetBalanceAsync(craftsman.Id);

        result.Balance.Should().Be(42);
    }

    // ── Signup grant + offer-accept charge (offer model) ─────────────────

    [Fact]
    public async Task GrantSignupCreditsAsync_GrantsTenCoins()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var result = await sut.GrantSignupCreditsAsync(craftsman.Id);

        result.Balance.Should().Be(10);
        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(10);
    }

    [Fact]
    public async Task GrantSignupCreditsAsync_IsIdempotent()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        await sut.GrantSignupCreditsAsync(craftsman.Id);
        await sut.GrantSignupCreditsAsync(craftsman.Id); // second call must not top up

        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(10);
    }

    [Fact]
    public async Task GrantSignupCreditsAsync_GrantsEvenWhenZeroBalanceRowExists()
    {
        // Scenario: craftsman viewed the Credits tab while pending, which created
        // a CreditBalance row with Balance=0 via GetOrCreateBalanceAsync. The
        // signup grant must still add the 10 coins.
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 0 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var result = await sut.GrantSignupCreditsAsync(craftsman.Id);

        result.Balance.Should().Be(10);
        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(10);
    }

    [Fact]
    public async Task ChargeOfferAcceptAsync_DeductsCostAndUnlocksContact()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);
        var jobId = Guid.NewGuid();

        var remaining = await sut.ChargeOfferAcceptAsync(craftsman.Id, jobId);

        remaining.Should().Be(6); // 10 - 4
        (await sut.IsJobUnlockedAsync(craftsman.Id, jobId)).Should().BeTrue();
    }

    [Fact]
    public async Task ChargeOfferAcceptAsync_InsufficientBalance_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 2 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var act = () => sut.ChargeOfferAcceptAsync(craftsman.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient coins*");
    }

    // ── Unlock cost ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0.0, 1)]
    [InlineData(50.0, 1)]
    [InlineData(99.99, 1)]
    [InlineData(100.0, 2)]
    [InlineData(200.0, 2)]
    [InlineData(299.99, 2)]
    [InlineData(300.0, 3)]
    [InlineData(500.0, 3)]
    [InlineData(799.99, 3)]
    [InlineData(800.0, 5)]
    [InlineData(5000.0, 5)]
    public void CalculateUnlockCost_CorrectForEachBudgetRange(double? budgetDouble, int expectedCost)
    {
        decimal? budget = budgetDouble.HasValue ? (decimal)budgetDouble.Value : null;
        var sut = CreateSut(TestDbContextFactory.Create());
        sut.CalculateUnlockCost(budget).Should().Be(expectedCost);
    }

    // ── Unlock job ───────────────────────────────────────────────────────

    [Fact]
    public async Task UnlockJob_DeductsCredits_WhenSufficientBalance()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(craftsman, customer);

        var job = new JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Test job",
            Budget = 200m, // 2 credits
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);

        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.UnlockJobAsync(craftsman.Id, job.Id);

        result.AlreadyUnlocked.Should().BeFalse();
        result.CreditsSpent.Should().Be(2);
        result.RemainingBalance.Should().Be(8);
        result.Job.Should().NotBeNull();
        result.Job!.IsUnlocked.Should().BeTrue();
    }

    [Fact]
    public async Task UnlockJob_ThrowsInsufficient_WhenBalanceTooLow()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(craftsman, customer);

        var job = new JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Expensive job",
            Budget = 1000m, // 5 credits
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);

        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 2 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.UnlockJobAsync(craftsman.Id, job.Id);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient credits*");
    }

    [Fact]
    public async Task UnlockJob_IsIdempotent_WhenAlreadyUnlocked()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(craftsman, customer);

        var job = new JobRequest
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            TradeType = TradeType.Plumber,
            Description = "Already unlocked",
            Budget = 200m,
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);

        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        db.JobUnlocks.Add(new JobUnlock
        {
            CraftsmanId = craftsman.Id,
            JobRequestId = job.Id,
            CreditsSpent = 2
        });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.UnlockJobAsync(craftsman.Id, job.Id);

        result.AlreadyUnlocked.Should().BeTrue();
        result.CreditsSpent.Should().Be(0);
        result.RemainingBalance.Should().Be(10); // no deduction
    }

    // ── Purchase credits ─────────────────────────────────────────────────

    [Fact]
    public async Task PurchaseCredits_CreatesCheckout_ForEachPack()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.PurchaseCreditsAsync(craftsman.Id,
            new PurchaseCreditsRequest { Pack = CreditPackType.Standard });

        result.PurchaseId.Should().NotBeEmpty();
        // NoOp gateway returns RequiresAction=false, no checkout URL
        result.RequiresPayment.Should().BeFalse();
    }

    // ── Webhook ──────────────────────────────────────────────────────────

    [Fact]
    public async Task HandleWebhook_GrantsCredits_WhenPurchasePaid()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);

        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Pro,
            CreditsGranted = 30,
            AmountGel = 60m,
            ExternalPaymentId = "bog-order-123",
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 5 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var handled = await sut.HandleCreditPurchaseWebhookAsync("bog-order-123", "success");

        handled.Should().BeTrue();
        var balance = await sut.GetBalanceAsync(craftsman.Id);
        balance.Balance.Should().Be(35); // 5 + 30
    }

    [Fact]
    public async Task HandleWebhook_DoesNotDoubleGrant()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);

        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Starter,
            CreditsGranted = 5,
            AmountGel = 15m,
            ExternalPaymentId = "bog-order-456",
            Status = CreditPurchaseStatus.Paid,
            PaidAt = DateTime.UtcNow.AddMinutes(-5),
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 5 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var handled = await sut.HandleCreditPurchaseWebhookAsync("bog-order-456", "success");

        handled.Should().BeTrue(); // idempotent
        var balance = await sut.GetBalanceAsync(craftsman.Id);
        balance.Balance.Should().Be(5); // NOT 10 — no double-grant
    }

    // ── Admin grant ──────────────────────────────────────────────────────

    [Fact]
    public async Task AdminGrantCredits_IncreasesBalance()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();

        var adminId = Guid.NewGuid();
        var sut = CreateSut(db);

        var result = await sut.AdminGrantCreditsAsync(adminId,
            new AdminGrantCreditsRequest { CraftsmanId = craftsman.Id, Credits = 25, Reason = "Onboarding bonus" });

        result.Balance.Should().Be(35);
    }

    // ── Available packs ──────────────────────────────────────────────────

    [Fact]
    public void GetAvailablePacks_Returns3Packs()
    {
        var sut = CreateSut(TestDbContextFactory.Create());
        var packs = sut.GetAvailablePacks();

        packs.Should().HaveCount(3);
        packs.Should().Contain(p => p.Pack == CreditPackType.Starter && p.Credits == 5);
        packs.Should().Contain(p => p.Pack == CreditPackType.Standard && p.Credits == 15);
        packs.Should().Contain(p => p.Pack == CreditPackType.Pro && p.Credits == 30);
    }

    // ── IsJobUnlocked / GetUnlockedJobIds ────────────────────────────────

    [Fact]
    public async Task IsJobUnlocked_ReturnsFalse_WhenNotUnlocked()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db);

        var result = await sut.IsJobUnlockedAsync(Guid.NewGuid(), Guid.NewGuid());
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetUnlockedJobIds_ReturnsOnlyUnlocked()
    {
        using var db = TestDbContextFactory.Create();
        var craftsmanId = Guid.NewGuid();
        var job1 = Guid.NewGuid();
        var job2 = Guid.NewGuid();
        var job3 = Guid.NewGuid();

        db.JobUnlocks.Add(new JobUnlock { CraftsmanId = craftsmanId, JobRequestId = job1, CreditsSpent = 2 });
        db.JobUnlocks.Add(new JobUnlock { CraftsmanId = craftsmanId, JobRequestId = job3, CreditsSpent = 1 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.GetUnlockedJobIdsAsync(craftsmanId, [job1, job2, job3]);

        result.Should().HaveCount(2);
        result.Should().Contain(job1);
        result.Should().Contain(job3);
        result.Should().NotContain(job2);
    }

    // ── Transactions ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetTransactions_ReturnsPaged()
    {
        using var db = TestDbContextFactory.Create();
        var craftsmanId = Guid.NewGuid();

        for (int i = 0; i < 5; i++)
        {
            db.CreditTransactions.Add(new CreditTransaction
            {
                CraftsmanId = craftsmanId,
                Amount = i + 1,
                BalanceAfter = (i + 1) * 5,
                Type = CreditTransactionType.Purchase,
                CreatedAt = DateTime.UtcNow.AddMinutes(-i),
            });
        }
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.GetTransactionsAsync(craftsmanId, page: 1, pageSize: 3);

        result.Should().HaveCount(3);
    }

    // ── Free stage ───────────────────────────────────────────────────────

    [Fact]
    public void IsFreeStage_ReturnsTrue_WhenConfigEnabled()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: true);

        sut.IsFreeStage.Should().BeTrue();
    }

    [Fact]
    public void IsFreeStage_ReturnsFalse_WhenConfigDisabled()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: false);

        sut.IsFreeStage.Should().BeFalse();
    }

    [Fact]
    public async Task FreeStage_IsJobUnlocked_AlwaysTrue()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: true);

        var result = await sut.IsJobUnlockedAsync(Guid.NewGuid(), Guid.NewGuid());
        result.Should().BeTrue();
    }

    [Fact]
    public async Task FreeStage_GetUnlockedJobIds_ReturnsAllProvided()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: true);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var result = await sut.GetUnlockedJobIdsAsync(Guid.NewGuid(), ids);

        result.Should().BeEquivalentTo(ids);
    }

    [Fact]
    public void FreeStage_CalculateUnlockCost_ReturnsZero()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: true);

        sut.CalculateUnlockCost(500m).Should().Be(0);
    }

    [Fact]
    public async Task FreeStage_GetBalance_IncludesFreeStageFlag()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = CreateSut(db, freeStage: true);
        var result = await sut.GetBalanceAsync(craftsman.Id);

        result.FreeStage.Should().BeTrue();
    }

    // ── Admin grant — negative credits ──────────────────────────────────

    [Fact]
    public async Task AdminGrantCredits_NegativeCredits_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.AdminGrantCreditsAsync(Guid.NewGuid(),
            new AdminGrantCreditsRequest { CraftsmanId = craftsman.Id, Credits = -5, Reason = "Oops" });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*positive*");
    }

    [Fact]
    public async Task AdminGrantCredits_ZeroCredits_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.AdminGrantCreditsAsync(Guid.NewGuid(),
            new AdminGrantCreditsRequest { CraftsmanId = craftsman.Id, Credits = 0, Reason = "Zero" });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*positive*");
    }

    // ── Admin grant — notification ──────────────────────────────────────

    [Fact]
    public async Task AdminGrantCreditsAsync_NotifiesCraftsman()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 5 });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        notifMock.Setup(x => x.NotifyAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<object?>(),
            It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CraftNow.API.Models.Entities.Notification());

        var sut = CreateSut(db, notifications: notifMock.Object);
        await sut.AdminGrantCreditsAsync(Guid.NewGuid(),
            new AdminGrantCreditsRequest { CraftsmanId = craftsman.Id, Credits = 10, Reason = "Welcome bonus" });

        notifMock.Verify(x => x.NotifyAsync(
            craftsman.Id, "credit.grant", It.Is<string>(s => s.Contains("10")),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<object?>(),
            true, It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── Admin deduct ────────────────────────────────────────────────────

    [Fact]
    public async Task AdminDeductCreditsAsync_DeductsAndNotifies()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 20 });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        notifMock.Setup(x => x.NotifyAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<object?>(),
            It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CraftNow.API.Models.Entities.Notification());

        var sut = CreateSut(db, notifications: notifMock.Object);
        var result = await sut.AdminDeductCreditsAsync(Guid.NewGuid(),
            new AdminDeductCreditsRequest { CraftsmanId = craftsman.Id, Credits = 7, Reason = "Penalty" });

        result.Balance.Should().Be(13);

        // Verify transaction was logged
        db.CreditTransactions.Should().ContainSingle(t =>
            t.CraftsmanId == craftsman.Id &&
            t.Amount == -7 &&
            t.Type == CreditTransactionType.AdminDeduct);

        // Verify notification was sent
        notifMock.Verify(x => x.NotifyAsync(
            craftsman.Id, "credit.deduct", It.Is<string>(s => s.Contains("7")),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<object?>(),
            true, It.IsAny<string?>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AdminDeductCreditsAsync_InsufficientBalance_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 3 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.AdminDeductCreditsAsync(Guid.NewGuid(),
            new AdminDeductCreditsRequest { CraftsmanId = craftsman.Id, Credits = 10 });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot deduct*only has 3*");
    }

    [Fact]
    public async Task AdminDeductCreditsAsync_ZeroCredits_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.AdminDeductCreditsAsync(Guid.NewGuid(),
            new AdminDeductCreditsRequest { CraftsmanId = craftsman.Id, Credits = 0 });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*positive*");
    }
}
