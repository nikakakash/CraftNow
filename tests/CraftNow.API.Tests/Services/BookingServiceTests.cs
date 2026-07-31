using FluentAssertions;
using Moq;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class BookingServiceTests
{
    [Fact]
    public async Task CreateBookingAsync_ValidRequest_ReturnsBookingDto()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.Should().NotBeNull();
        result.Description.Should().Be("Fix the sink");
    }

    [Fact]
    public async Task CreateBookingAsync_SetsPendingStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.Status.Should().Be(BookingStatus.Pending);
    }

    [Fact]
    public async Task CreateBookingAsync_AssignsNewGuidId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateBookingAsync_SetsCustomerId()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.CustomerId.Should().Be(customer.Id);
    }

    [Fact]
    public async Task CreateBookingAsync_MapsRequestFieldsCorrectly()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var preferredDate = DateTime.UtcNow.AddDays(5);
        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Electrician,
            Description = "Rewire the kitchen",
            PreferredDate = preferredDate
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.CraftsmanId.Should().Be(craftsman.Id);
        result.TradeType.Should().Be(TradeType.Electrician);
        result.Description.Should().Be("Rewire the kitchen");
        result.PreferredDate.Should().BeCloseTo(preferredDate, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task CreateBookingAsync_ReturnsDtoWithCustomerAndCraftsmanNames()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer(firstName: "Nino", lastName: "Gelashvili");
        var craftsman = TestDataSeeder.CreateCraftsman(firstName: "Gio", lastName: "Beridze");
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = craftsman.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix the sink",
            PreferredDate = DateTime.UtcNow.AddDays(3)
        };

        // Act
        var result = await sut.CreateBookingAsync(customer.Id, request);

        // Assert
        result.CustomerName.Should().Be("Nino Gelashvili");
        result.CraftsmanName.Should().Be("Gio Beridze");
    }

    [Fact]
    public async Task GetBookingByIdAsync_ExistingBooking_ReturnsDto()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingByIdAsync(booking.Id, customer.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(booking.Id);
    }

    [Fact]
    public async Task GetBookingByIdAsync_NonExistentId_ReturnsNull()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingByIdAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetBookingByIdAsync_ViewerIsNeitherParty_ReturnsNull()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var stranger = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(customer, craftsman, stranger);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingByIdAsync(booking.Id, stranger.Id);

        // Assert — null, not an exception: "not yours" must be indistinguishable from
        // "doesn't exist" so booking ids can't be probed for existence.
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetBookingByIdAsync_ViewerIsCraftsman_ReturnsBooking()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act — both parties to a booking can read it, not just the customer.
        var result = await sut.GetBookingByIdAsync(booking.Id, craftsman.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(booking.Id);
    }

    [Fact]
    public async Task GetBookingByIdAsync_IncludesCustomerInfo()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer(firstName: "Nino", lastName: "Gelashvili");
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingByIdAsync(booking.Id, customer.Id);

        // Assert
        result.Should().NotBeNull();
        result!.CustomerId.Should().Be(customer.Id);
        result.CustomerName.Should().Be("Nino Gelashvili");
    }

    [Fact]
    public async Task GetBookingByIdAsync_IncludesCraftsmanInfo()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman(firstName: "Gio", lastName: "Beridze");
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingByIdAsync(booking.Id, customer.Id);

        // Assert
        result.Should().NotBeNull();
        result!.CraftsmanId.Should().Be(craftsman.Id);
        result.CraftsmanName.Should().Be("Gio Beridze");
    }

    [Fact]
    public async Task GetBookingsForUserAsync_AsCustomer_ReturnsBookings()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id));
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingsForUserAsync(customer.Id);

        // Assert
        result.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task GetBookingsForUserAsync_AsCraftsman_ReturnsBookings()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        db.Bookings.Add(TestDataSeeder.CreateBooking(customer.Id, craftsman.Id));
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingsForUserAsync(craftsman.Id);

        // Assert
        result.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task GetBookingsForUserAsync_AsBoth_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var userA = TestDataSeeder.CreateCustomer();
        var userB = TestDataSeeder.CreateCraftsman();
        // userA is customer in booking1, craftsman-role user in booking2
        // For this test, userA appears as both customer and craftsman in different bookings
        var craftsmanC = TestDataSeeder.CreateCraftsman(phone: "+995591000003");
        db.Users.AddRange(userA, userB, craftsmanC);
        await db.SaveChangesAsync();

        // userA is customer
        db.Bookings.Add(TestDataSeeder.CreateBooking(userA.Id, userB.Id));
        // userA is referenced as craftsman (even if they are Customer role, the FK still works)
        db.Bookings.Add(TestDataSeeder.CreateBooking(craftsmanC.Id, userA.Id));
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingsForUserAsync(userA.Id);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetBookingsForUserAsync_NoBookings_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingsForUserAsync(customer.Id);

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetBookingsForUserAsync_OrderedByCreatedAtDescending()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var older = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        older.CreatedAt = DateTime.UtcNow.AddDays(-5);
        var newer = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        newer.CreatedAt = DateTime.UtcNow;
        db.Bookings.AddRange(older, newer);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.GetBookingsForUserAsync(customer.Id);

        // Assert
        result.Items.Should().HaveCount(2);
        result.Items[0].CreatedAt.Should().BeAfter(result.Items[1].CreatedAt);
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_ValidCraftsman_UpdatesStatus()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Accepted);

        // Assert
        result.Status.Should().Be(BookingStatus.Accepted);
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_SetsUpdatedAt()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());
        var beforeUpdate = DateTime.UtcNow;

        // Act
        await sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Accepted);

        // Assert
        var updated = await db.Bookings.FindAsync(booking.Id);
        updated!.UpdatedAt.Should().NotBeNull();
        updated.UpdatedAt!.Value.Should().BeOnOrAfter(beforeUpdate);
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_BookingNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var act = () => sut.UpdateBookingStatusAsync(Guid.NewGuid(), Guid.NewGuid(), BookingStatus.Accepted);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Booking not found*");
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_WrongCraftsman_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var otherCraftsman = TestDataSeeder.CreateCraftsman(phone: "+995591000099");
        db.Users.AddRange(customer, craftsman, otherCraftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var act = () => sut.UpdateBookingStatusAsync(booking.Id, otherCraftsman.Id, BookingStatus.Accepted);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Only the assigned craftsman*");
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_ReturnsUpdatedDto()
    {
        // Arrange — booking starts Accepted (not Pending) so Completed is a
        // legal transition under the M10 state machine. The old test went
        // Pending → Completed, which should never have been legal.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(
            customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        // Act
        var result = await sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Completed);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(booking.Id);
        result.Status.Should().Be(BookingStatus.Completed);
        result.CustomerName.Should().NotBeNullOrEmpty();
        result.CraftsmanName.Should().NotBeNullOrEmpty();
    }

    // --- H5: booking creation role guards ---

    [Fact]
    public async Task CreateBookingAsync_SelfBooking_Throws()
    {
        // A customer cannot book their own account. Without this guard, the
        // Booking table ends up with CustomerId == CraftsmanId rows, which
        // the UI can't represent and every notification about them misfires.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = customer.Id, // self
            TradeType = TradeType.Plumber,
            Description = "Book myself",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };

        var act = () => sut.CreateBookingAsync(customer.Id, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*cannot book yourself*");
        db.Bookings.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateBookingAsync_TargetIsNotCraftsman_Throws()
    {
        // Customer A tries to book Customer B as if they were a craftsman.
        // Must reject — booking only makes sense against Role == Craftsman.
        using var db = TestDbContextFactory.Create();
        var customerA = TestDataSeeder.CreateCustomer();
        var customerB = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(customerA, customerB);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = customerB.Id,
            TradeType = TradeType.Plumber,
            Description = "Whatever",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };

        var act = () => sut.CreateBookingAsync(customerA.Id, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*craftsman*");
    }

    [Fact]
    public async Task CreateBookingAsync_TargetCraftsmanMissing_Throws()
    {
        // If the target doesn't exist at all (stale id in a URL, typo,
        // deleted account), fail cleanly rather than inserting an orphan row.
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = Guid.NewGuid(), // doesn't exist
            TradeType = TradeType.Plumber,
            Description = "Whatever",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };

        var act = () => sut.CreateBookingAsync(customer.Id, request);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetBookingByIdAsync_AsCustomer_ReturnsDto()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.GetBookingByIdAsync(booking.Id, customer.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(booking.Id);
    }

    [Fact]
    public async Task GetBookingByIdAsync_AsCraftsman_ReturnsDto()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.GetBookingByIdAsync(booking.Id, craftsman.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(booking.Id);
    }

    [Fact]
    public async Task GetBookingByIdAsync_NotOwner_ReturnsNull()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        var stranger = TestDataSeeder.CreateCustomer();
        db.Users.AddRange(customer, craftsman, stranger);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.GetBookingByIdAsync(booking.Id, stranger.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateBookingAsync_TargetCraftsmanBanned_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var banned = TestDataSeeder.CreateCraftsman();
        banned.IsBanned = true;
        db.Users.AddRange(customer, banned);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = banned.Id,
            TradeType = TradeType.Plumber,
            Description = "Whatever",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };

        var act = () => sut.CreateBookingAsync(customer.Id, request);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // --- Phone number visibility by booking status ---

    [Fact]
    public async Task GetBookingsForUserAsync_PendingBooking_HidesPhoneNumbers()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Pending);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.GetBookingsForUserAsync(customer.Id);

        var dto = result.Items.Should().ContainSingle().Subject;
        dto.CustomerPhone.Should().BeEmpty("phone hidden until accepted");
        dto.CraftsmanPhone.Should().BeEmpty("phone hidden until accepted");
        dto.CustomerWhatsApp.Should().BeEmpty();
        dto.CraftsmanWhatsApp.Should().BeEmpty();
        dto.ContactPhone.Should().BeNull();
    }

    [Fact]
    public async Task GetBookingsForUserAsync_AcceptedBooking_RevealsPhoneNumbers()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.GetBookingsForUserAsync(customer.Id);

        var dto = result.Items.Should().ContainSingle().Subject;
        dto.CraftsmanPhone.Should().NotBeEmpty("phone revealed after acceptance");
        dto.CustomerPhone.Should().NotBeEmpty("phone revealed after acceptance");
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_AcceptToComplete_KeepsPhonesVisible()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id, status: BookingStatus.Accepted);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var result = await sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Completed);

        result.CraftsmanPhone.Should().NotBeEmpty("phone stays visible after completion");
        result.CustomerPhone.Should().NotBeEmpty("phone stays visible after completion");
    }

    // --- Credit charge on booking acceptance ---

    [Fact]
    public async Task UpdateBookingStatusAsync_Accept_CallsChargeBookingAccept()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var creditsMock = new Mock<ICreditService>();
        creditsMock.Setup(x => x.ChargeBookingAcceptAsync(craftsman.Id, booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(6);
        var sut = new BookingService(db, creditsMock.Object, TestDoubles.NoOpNotifications());

        await sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Accepted);

        creditsMock.Verify(x => x.ChargeBookingAcceptAsync(craftsman.Id, booking.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_InsufficientCoins_ThrowsAndStaysPending()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var creditsMock = new Mock<ICreditService>();
        creditsMock.Setup(x => x.ChargeBookingAcceptAsync(craftsman.Id, booking.Id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Insufficient coins. You need 4 coins but have 0."));
        var sut = new BookingService(db, creditsMock.Object, TestDoubles.NoOpNotifications());

        var act = () => sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Accepted);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient coins*");

        // Booking must remain Pending — the charge failed before status was set.
        var dbBooking = await db.Bookings.FindAsync(booking.Id);
        dbBooking!.Status.Should().Be(BookingStatus.Pending);
    }

    // --- Verification gate ---

    [Fact]
    public async Task CreateBookingAsync_UnverifiedCraftsman_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var unverified = TestDataSeeder.CreateCraftsman();
        unverified.IsVerified = false;
        unverified.VerificationStatus = VerificationStatus.Pending;
        db.Users.AddRange(customer, unverified);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var request = new CreateBookingRequest
        {
            CraftsmanId = unverified.Id,
            TradeType = TradeType.Plumber,
            Description = "Fix sink",
            PreferredDate = DateTime.UtcNow.AddDays(1),
        };

        var act = () => sut.CreateBookingAsync(customer.Id, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not accepting new bookings*");
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_UnverifiedCraftsman_CannotAccept()
    {
        using var db = TestDbContextFactory.Create();
        var customer = TestDataSeeder.CreateCustomer();
        var craftsman = TestDataSeeder.CreateCraftsman();
        craftsman.IsVerified = false;
        craftsman.VerificationStatus = VerificationStatus.Pending;
        db.Users.AddRange(customer, craftsman);
        await db.SaveChangesAsync();

        var booking = TestDataSeeder.CreateBooking(customer.Id, craftsman.Id);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        var sut = new BookingService(db, TestDoubles.NoOpCreditService(), TestDoubles.NoOpNotifications());

        var act = () => sut.UpdateBookingStatusAsync(booking.Id, craftsman.Id, BookingStatus.Accepted);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*verified*");
    }
}
