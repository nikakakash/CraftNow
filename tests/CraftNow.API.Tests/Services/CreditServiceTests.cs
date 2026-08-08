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
    /// <summary>
    /// True if the notification metadata object serializes to JSON containing
    /// <c>"prop":value</c>. Kept as a plain method (not an inline lambda) because
    /// expression trees can't call <c>JsonSerializer.Serialize</c> with its
    /// omitted optional argument (CS0854).
    /// </summary>
    private static bool MetaHas(object? metadata, string prop, int value) =>
        metadata != null
        && System.Text.Json.JsonSerializer.Serialize(metadata).Contains($"\"{prop}\":{value}");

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
    public async Task GrantSignupCreditsAsync_GrantsSevenCoins()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var result = await sut.GrantSignupCreditsAsync(craftsman.Id);

        result.Balance.Should().Be(7);
        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(7);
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

        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(7);
    }

    [Fact]
    public async Task GrantSignupCreditsAsync_GrantsEvenWhenZeroBalanceRowExists()
    {
        // Scenario: craftsman viewed the Credits tab while pending, which created
        // a CreditBalance row with Balance=0 via GetOrCreateBalanceAsync. The
        // signup grant must still add the free coins.
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 0 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var result = await sut.GrantSignupCreditsAsync(craftsman.Id);

        result.Balance.Should().Be(7);
        (await sut.GetBalanceAsync(craftsman.Id)).Balance.Should().Be(7);
    }

    [Fact]
    public async Task ChargeOfferAcceptAsync_DeductsBudgetScaledCostAndUnlocksContact()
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
            Description = "Mid-budget job",
            Budget = 200m, // 100–300 tier → 3 coins
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var remaining = await sut.ChargeOfferAcceptAsync(craftsman.Id, job.Id);

        remaining.Should().Be(7); // 10 - 3
        (await sut.IsJobUnlockedAsync(craftsman.Id, job.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task ChargeOfferAcceptAsync_NoBudgetJob_ChargesBaseTier()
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
            Description = "No budget given",
            Budget = null, // base tier → 2 coins
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var remaining = await sut.ChargeOfferAcceptAsync(craftsman.Id, job.Id);

        remaining.Should().Be(8); // 10 - 2
    }

    [Fact]
    public async Task ChargeOfferAcceptAsync_InsufficientBalance_Throws()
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
            Description = "Big job",
            Budget = 1000m, // 800+ tier → 6 coins
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 2 });
        await db.SaveChangesAsync();
        var sut = CreateSut(db);

        var act = () => sut.ChargeOfferAcceptAsync(craftsman.Id, job.Id);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient coins*");
    }

    // ── Unlock cost ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(null, 2)]
    [InlineData(0.0, 2)]
    [InlineData(50.0, 2)]
    [InlineData(99.99, 2)]
    [InlineData(100.0, 3)]
    [InlineData(200.0, 3)]
    [InlineData(299.99, 3)]
    [InlineData(300.0, 4)]
    [InlineData(500.0, 4)]
    [InlineData(799.99, 4)]
    [InlineData(800.0, 6)]
    [InlineData(5000.0, 6)]
    public void CalculateUnlockCost_CorrectForEachBudgetRange(double? budgetDouble, int expectedCost)
    {
        decimal? budget = budgetDouble.HasValue ? (decimal)budgetDouble.Value : null;
        var sut = CreateSut(TestDbContextFactory.Create());
        sut.CalculateUnlockCost(budget).Should().Be(expectedCost);
    }

    // ── Advertised accept costs ──────────────────────────────────────────
    // These are what the API publishes to the client. They must be *derived* from the tier
    // table, never a separate configured number — a config value that disagreed with what
    // was actually charged is what made the UI refuse accepts craftsmen could afford.

    [Fact]
    public void BaseAcceptCost_MatchesTheNoBudgetTier()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db);

        sut.BaseAcceptCost.Should().Be(2);
        sut.BaseAcceptCost.Should().Be(sut.CalculateUnlockCost(null));
    }

    [Fact]
    public void MaxAcceptCost_MatchesTheTopTier()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db);

        sut.MaxAcceptCost.Should().Be(6);
        sut.MaxAcceptCost.Should().Be(sut.CalculateUnlockCost(10_000m));
    }

    [Fact]
    public void FreeStage_AdvertisedAcceptCosts_AreZero()
    {
        using var db = TestDbContextFactory.Create();
        var sut = CreateSut(db, freeStage: true);

        sut.BaseAcceptCost.Should().Be(0);
        sut.MaxAcceptCost.Should().Be(0);
    }

    [Fact]
    public async Task GetBalance_PublishesBothAdvertisedAcceptCosts()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        await db.SaveChangesAsync();

        var result = await CreateSut(db).GetBalanceAsync(craftsman.Id);

        result.BaseAcceptCost.Should().Be(2);
        result.MaxAcceptCost.Should().Be(6);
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
            Budget = 200m, // 100–300 tier → 3 credits
            Status = JobRequestStatus.Open,
        };
        db.JobRequests.Add(job);

        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 10 });
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var result = await sut.UnlockJobAsync(craftsman.Id, job.Id);

        result.AlreadyUnlocked.Should().BeFalse();
        result.CreditsSpent.Should().Be(3);
        result.RemainingBalance.Should().Be(7);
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

    // ── Purchase receipt email ───────────────────────────────────────────

    [Fact]
    public async Task HandleWebhook_SendsReceiptEmail_WhenPaid()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Standard,
            CreditsGranted = 45,
            AmountGel = 55m,
            ExternalPaymentId = "flitt-paid-1",
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 0 });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        notifMock.Setup(x => x.NotifyAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<bool>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CraftNow.API.Models.Entities.Notification());

        var sut = CreateSut(db, notifications: notifMock.Object);
        await sut.HandleCreditPurchaseWebhookAsync("flitt-paid-1", "success");

        // Receipt email: type credit.purchase, alsoEmail=true, Georgian subject + coins in text body.
        notifMock.Verify(x => x.NotifyAsync(
            craftsman.Id, "credit.purchase", It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.Is<object?>(m => MetaHas(m, "credits", 45) && MetaHas(m, "balance", 45)),
            true,
            It.Is<string?>(s => s != null && s.Contains("დადასტურდა")),
            It.Is<string?>(h => h != null && h.Contains("45 მონეტა")),
            It.Is<string?>(t => t != null && t.Contains("45 მონეტა")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleWebhook_DoesNotSendReceiptEmail_WhenFailed()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Standard,
            CreditsGranted = 45,
            AmountGel = 55m,
            ExternalPaymentId = "flitt-failed-1",
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        var sut = CreateSut(db, notifications: notifMock.Object);
        await sut.HandleCreditPurchaseWebhookAsync("flitt-failed-1", "failed");

        notifMock.Verify(x => x.NotifyAsync(
            It.IsAny<Guid>(), "credit.purchase", It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<bool>(), It.IsAny<string?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Reconcile on return ──────────────────────────────────────────────

    [Fact]
    public async Task ReconcilePurchase_CreditsCoins_WhenGatewayReportsApproved()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Starter,
            CreditsGranted = 15,
            AmountGel = 20m,
            ExternalPaymentId = "flitt-order-xyz",
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 1 });
        await db.SaveChangesAsync();

        var gwMock = new Mock<IPaymentGateway>();
        gwMock.Setup(g => g.GetStatusAsync(purchase.Id.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentWebhookEvent("flitt.status", purchase.Id.ToString(), 20m, "success",
                new Dictionary<string, string>()));

        var sut = CreateSut(db, gateway: gwMock.Object);
        var result = await sut.ReconcilePurchaseAsync(craftsman.Id, purchase.Id);

        result.Status.Should().Be("paid");
        result.Balance.Should().Be(16); // 1 + 15
        result.CreditsGranted.Should().Be(15);
    }

    [Fact]
    public async Task ReconcilePurchase_IsIdempotent_WhenAlreadyPaid()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Starter,
            CreditsGranted = 15,
            AmountGel = 20m,
            ExternalPaymentId = "flitt-order-abc",
            Status = CreditPurchaseStatus.Paid,
            PaidAt = DateTime.UtcNow.AddMinutes(-1),
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 15 });
        await db.SaveChangesAsync();

        var gwMock = new Mock<IPaymentGateway>();
        var sut = CreateSut(db, gateway: gwMock.Object);
        var result = await sut.ReconcilePurchaseAsync(craftsman.Id, purchase.Id);

        result.Status.Should().Be("paid");
        result.Balance.Should().Be(15); // unchanged — no double credit
        gwMock.Verify(g => g.GetStatusAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReconcilePurchase_StaysPending_WhenGatewayReportsProcessing()
    {
        using var db = TestDbContextFactory.Create();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.Add(craftsman);
        var purchase = new CreditPurchase
        {
            CraftsmanId = craftsman.Id,
            Pack = CreditPackType.Starter,
            CreditsGranted = 15,
            AmountGel = 20m,
            ExternalPaymentId = "flitt-order-pending",
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        db.CreditBalances.Add(new CreditBalance { CraftsmanId = craftsman.Id, Balance = 1 });
        await db.SaveChangesAsync();

        var gwMock = new Mock<IPaymentGateway>();
        gwMock.Setup(g => g.GetStatusAsync(purchase.Id.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentWebhookEvent("flitt.status", purchase.Id.ToString(), 20m, "processing",
                new Dictionary<string, string>()));

        var sut = CreateSut(db, gateway: gwMock.Object);
        var result = await sut.ReconcilePurchaseAsync(craftsman.Id, purchase.Id);

        result.Status.Should().Be("pending");
        result.Balance.Should().Be(1); // no credit yet
    }

    [Fact]
    public async Task ReconcilePurchase_OtherCraftsman_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var owner = TestDataSeeder.CreateCraftsman();
        db.Users.Add(owner);
        var purchase = new CreditPurchase
        {
            CraftsmanId = owner.Id,
            Pack = CreditPackType.Starter,
            CreditsGranted = 15,
            AmountGel = 20m,
            Status = CreditPurchaseStatus.Pending,
        };
        db.CreditPurchases.Add(purchase);
        await db.SaveChangesAsync();

        var sut = CreateSut(db);
        var act = () => sut.ReconcilePurchaseAsync(Guid.NewGuid(), purchase.Id);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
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
        packs.Should().Contain(p => p.Pack == CreditPackType.Starter && p.Credits == 15);
        packs.Should().Contain(p => p.Pack == CreditPackType.Standard && p.Credits == 45);
        packs.Should().Contain(p => p.Pack == CreditPackType.Pro && p.Credits == 100);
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
            It.IsAny<string?>(), It.IsAny<string?>(),
            It.Is<object?>(m => MetaHas(m, "credits", 10)),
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
            It.IsAny<string?>(), It.IsAny<string?>(),
            It.Is<object?>(m => MetaHas(m, "credits", 7)),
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
