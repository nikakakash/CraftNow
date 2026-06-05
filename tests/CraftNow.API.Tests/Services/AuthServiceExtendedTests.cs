using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class AuthServiceExtendedTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly AuthService _sut;

    public AuthServiceExtendedTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["Jwt:Key"]).Returns("SuperSecretKeyForTestingPurposes1234567890!");
        configMock.Setup(c => c["Jwt:Issuer"]).Returns("CraftNow");
        configMock.Setup(c => c["Jwt:Audience"]).Returns("CraftNow");

        _sut = new AuthService(
            TestDbContextFactory.Create(),
            _userManagerMock.Object,
            configMock.Object,
            TestDoubles.NoOpRefreshTokens(),
            TestDoubles.NoOpEmail(),
            TestDoubles.NoOpGeocoder(),
            TestDoubles.NoOpCreditService(),
            TestDoubles.NoOpNotifications(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthService>.Instance);
    }

    private ApplicationUser CreateTestUser() => new()
    {
        Id = Guid.NewGuid(),
        UserName = "+995591000000",
        PhoneNumber = "+995591000000",
        Email = "john@example.com",
        FirstName = "John",
        LastName = "Doe",
        Role = UserRole.Customer,
        Bio = "Original bio",
        City = "Tbilisi",
        Trades = [],
        SecurityStamp = Guid.NewGuid().ToString()
    };

    // --- UpdateProfileAsync Tests ---

    // 1
    [Fact]
    public async Task UpdateProfileAsync_ValidRequest_UpdatesFields()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            Bio = "New bio",
            City = "Batumi"
        };

        // Act
        await _sut.UpdateProfileAsync(user.Id, request);

        // Assert
        user.FirstName.Should().Be("Jane");
        user.LastName.Should().Be("Smith");
        user.Bio.Should().Be("New bio");
        user.City.Should().Be("Batumi");
        _userManagerMock.Verify(x => x.UpdateAsync(user), Times.Once);
    }

    // 2
    [Fact]
    public async Task UpdateProfileAsync_PartialUpdate_OnlyChangesProvidedFields()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest
        {
            FirstName = "Updated"
            // All other fields are null -> should not change
        };

        // Act
        await _sut.UpdateProfileAsync(user.Id, request);

        // Assert
        user.FirstName.Should().Be("Updated");
        user.LastName.Should().Be("Doe"); // unchanged
        user.Bio.Should().Be("Original bio"); // unchanged
        user.City.Should().Be("Tbilisi"); // unchanged
    }

    // 3
    [Fact]
    public async Task UpdateProfileAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString())).ReturnsAsync((ApplicationUser?)null);

        var request = new UpdateProfileRequest { FirstName = "Test" };

        // Act
        var act = () => _sut.UpdateProfileAsync(userId, request);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*User not found*");
    }

    // 4 — Craftsman "accepting new work" toggle.
    [Fact]
    public async Task UpdateProfileAsync_SettingIsAvailableFalse_FlipsTheFlag()
    {
        // The craftsman-settings toggle sends `isAvailable: false` on the
        // PATCH payload when the craftsman marks themselves as "not accepting
        // new work". Persistence must mirror that exactly — nothing else on
        // the server flips this flag, so if the service drops the field the
        // craftsman has no way to appear "busy" in search results.
        var user = CreateTestUser();
        user.IsAvailable = true; // default
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest { IsAvailable = false };

        await _sut.UpdateProfileAsync(user.Id, request);

        user.IsAvailable.Should().BeFalse();
    }

    // 5 — The mirror: explicitly switching back to available.
    [Fact]
    public async Task UpdateProfileAsync_SettingIsAvailableTrue_FlipsTheFlag()
    {
        var user = CreateTestUser();
        user.IsAvailable = false;
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest { IsAvailable = true };

        await _sut.UpdateProfileAsync(user.Id, request);

        user.IsAvailable.Should().BeTrue();
    }

    // 6 — Null means "don't touch", mirroring the rest of UpdateProfileRequest.
    [Fact]
    public async Task UpdateProfileAsync_IsAvailableNull_LeavesFlagUnchanged()
    {
        var user = CreateTestUser();
        user.IsAvailable = true;
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        // `IsAvailable` deliberately omitted.
        var request = new UpdateProfileRequest { FirstName = "Touch Something" };

        await _sut.UpdateProfileAsync(user.Id, request);

        user.IsAvailable.Should().BeTrue(); // unchanged
    }

    // 7 — H1 (email uniqueness): trying to change your email to one that
    // another live user already holds must be rejected. Without this guard,
    // a user can squat any email (e.g. admin@craftnow.ge) and then hijack the
    // password-reset flow for that address.
    [Fact]
    public async Task UpdateProfileAsync_EmailAlreadyTakenByAnotherUser_ThrowsInvalidOperationException()
    {
        var user = CreateTestUser();
        user.Email = "me@example.com";
        user.NormalizedEmail = "ME@EXAMPLE.COM";

        var otherUser = CreateTestUser();
        otherUser.Id = Guid.NewGuid();
        otherUser.Email = "taken@example.com";
        otherUser.NormalizedEmail = "TAKEN@EXAMPLE.COM";

        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.NormalizeEmail("taken@example.com")).Returns("TAKEN@EXAMPLE.COM");
        _userManagerMock.Setup(x => x.FindByEmailAsync("taken@example.com")).ReturnsAsync(otherUser);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest { Email = "taken@example.com" };

        var act = () => _sut.UpdateProfileAsync(user.Id, request);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already in use*");
        // User's email must not have been mutated.
        user.Email.Should().Be("me@example.com");
    }

    // 8 — The non-collision case: setting your email to a value nobody else
    // owns (or to your own current email — the FindByEmailAsync returns the
    // same user) must succeed. Guards against an over-aggressive duplicate
    // check that would block legitimate updates.
    [Fact]
    public async Task UpdateProfileAsync_EmailFreeOrSelf_UpdatesSuccessfully()
    {
        var user = CreateTestUser();
        user.Email = "old@example.com";
        user.NormalizedEmail = "OLD@EXAMPLE.COM";

        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.NormalizeEmail("new@example.com")).Returns("NEW@EXAMPLE.COM");
        _userManagerMock.Setup(x => x.FindByEmailAsync("new@example.com")).ReturnsAsync((ApplicationUser?)null);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var request = new UpdateProfileRequest { Email = "new@example.com" };

        await _sut.UpdateProfileAsync(user.Id, request);

        user.Email.Should().Be("new@example.com");
    }

    // 9
    [Fact]
    public async Task UpdateProfileAsync_UpdateFails_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Update failed" }));

        var request = new UpdateProfileRequest { FirstName = "New" };

        // Act
        var act = () => _sut.UpdateProfileAsync(user.Id, request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Update failed*");
    }

    // --- DeleteAccountAsync Tests ---

    [Fact]
    public async Task DeleteAccountAsync_ValidPassword_SoftDeletesAndAnonymizes()
    {
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "CorrectPassword!")).ReturnsAsync(true);
        _userManagerMock.Setup(x => x.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Customer" });
        _userManagerMock.Setup(x => x.NormalizeEmail(It.IsAny<string>())).Returns((string e) => e.ToUpperInvariant());
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        await _sut.DeleteAccountAsync(user.Id, "CorrectPassword!");

        user.IsDeleted.Should().BeTrue();
        user.DeletedAt.Should().NotBeNull();
        user.FirstName.Should().Be("Deleted");
        user.LastName.Should().Be("User");
        user.Email.Should().Contain("craftnow.invalid");
        user.PhoneNumber.Should().BeNull();
        user.Bio.Should().BeNull();
        user.ProfilePhotoUrl.Should().BeNull();
        user.PortfolioUrls.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAccountAsync_WrongPassword_ThrowsInvalidOperationException()
    {
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "WrongPassword!")).ReturnsAsync(false);

        var act = () => _sut.DeleteAccountAsync(user.Id, "WrongPassword!");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Incorrect password*");
        user.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAccountAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        var userId = Guid.NewGuid();
        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString())).ReturnsAsync((ApplicationUser?)null);

        var act = () => _sut.DeleteAccountAsync(userId, "AnyPassword!");

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*User not found*");
    }

    [Fact]
    public async Task DeleteAccountAsync_AdminAccount_ThrowsInvalidOperationException()
    {
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "CorrectPassword!")).ReturnsAsync(true);
        _userManagerMock.Setup(x => x.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Admin" });

        var act = () => _sut.DeleteAccountAsync(user.Id, "CorrectPassword!");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Admin accounts cannot be self-deleted*");
        user.IsDeleted.Should().BeFalse();
    }

    // --- ChangePasswordAsync Tests ---

    // 5
    [Fact]
    public async Task ChangePasswordAsync_ValidRequest_ChangesPassword()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.ChangePasswordAsync(user, "OldPassword1!", "NewPassword1!"))
            .ReturnsAsync(IdentityResult.Success);

        var request = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = "NewPassword1!"
        };

        // Act
        await _sut.ChangePasswordAsync(user.Id, request);

        // Assert
        _userManagerMock.Verify(
            x => x.ChangePasswordAsync(user, "OldPassword1!", "NewPassword1!"),
            Times.Once);
    }

    // 6
    [Fact]
    public async Task ChangePasswordAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString())).ReturnsAsync((ApplicationUser?)null);

        var request = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = "NewPassword1!"
        };

        // Act
        var act = () => _sut.ChangePasswordAsync(userId, request);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*User not found*");
    }

    // 7
    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock.Setup(x => x.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.ChangePasswordAsync(user, "WrongPassword!", "NewPassword1!"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Incorrect password." }));

        var request = new ChangePasswordRequest
        {
            CurrentPassword = "WrongPassword!",
            NewPassword = "NewPassword1!"
        };

        // Act
        var act = () => _sut.ChangePasswordAsync(user.Id, request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Incorrect password*");
    }
}
