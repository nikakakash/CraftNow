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

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IConfiguration> _configMock;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _configMock = new Mock<IConfiguration>();
        _configMock.Setup(c => c["Jwt:Key"]).Returns("SuperSecretKeyForTestingPurposes1234567890!");
        _configMock.Setup(c => c["Jwt:Issuer"]).Returns("CraftNow");
        _configMock.Setup(c => c["Jwt:Audience"]).Returns("CraftNow");

        _userManagerMock
            .Setup(x => x.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string>());

        _sut = new AuthService(
            _userManagerMock.Object,
            _configMock.Object,
            TestDoubles.NoOpRefreshTokens(),
            TestDoubles.NoOpEmail(),
            TestDoubles.NoOpGeocoder(),
            TestDoubles.NoOpCreditService(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthService>.Instance);
    }

    private RegisterRequest CreateRegisterRequest(
        UserRole role = UserRole.Customer,
        List<TradeType>? trades = null,
        string? bio = null) => new()
    {
        FirstName = "John",
        LastName = "Doe",
        PhoneNumber = "+995591000000",
        Email = "john@example.com",
        Password = "Password123!",
        Role = role,
        Trades = trades,
        Bio = bio
    };

    private void SetupCreateAsyncSuccess()
    {
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) =>
            {
                if (user.Id == Guid.Empty)
                    user.Id = Guid.NewGuid();
            })
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock
            .Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock
            .Setup(x => x.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string>());
    }

    private ApplicationUser CreateTestUser(UserRole role = UserRole.Customer) => new()
    {
        Id = Guid.NewGuid(),
        UserName = "+995591000000",
        PhoneNumber = "+995591000000",
        Email = "john@example.com",
        FirstName = "John",
        LastName = "Doe",
        Role = role,
        Trades = role == UserRole.Craftsman ? [TradeType.Plumber] : [],
        SecurityStamp = Guid.NewGuid().ToString()
    };

    // --- Register Tests ---

    [Fact]
    public async Task RegisterAsync_ValidCustomerRequest_ReturnsAuthResponseWithToken()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        var request = CreateRegisterRequest();

        // Act
        var result = await _sut.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrWhiteSpace();
        result.UserId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_ValidCraftsmanRequest_SetsTrades()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest(
            role: UserRole.Craftsman,
            trades: [TradeType.Plumber, TradeType.Electrician]);

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.Trades.Should().BeEquivalentTo([TradeType.Plumber, TradeType.Electrician]);
    }

    [Fact]
    public async Task RegisterAsync_CraftsmanWithNullTrades_SetsEmptyTrades()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest(role: UserRole.Craftsman, trades: null);

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.Trades.Should().BeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_CustomerRole_SetsEmptyTradesRegardlessOfInput()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest(
            role: UserRole.Customer,
            trades: [TradeType.Plumber, TradeType.Carpenter]);

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.Trades.Should().BeEmpty();
    }

    [Fact]
    public async Task RegisterAsync_CreateAsyncFails_ThrowsInvalidOperationException()
    {
        // Arrange
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Duplicate phone" }));

        var request = CreateRegisterRequest();

        // Act
        var act = () => _sut.RegisterAsync(request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Duplicate phone*");
    }

    [Fact]
    public async Task RegisterAsync_SetsUserNameToPhoneNumber()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest();

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.UserName.Should().Be(request.PhoneNumber);
    }

    [Fact]
    public async Task RegisterAsync_SetsEmailFromRequest()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest();

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task RegisterAsync_SetsBioFromRequest()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        ApplicationUser? capturedUser = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) => capturedUser = user)
            .ReturnsAsync(IdentityResult.Success);

        var request = CreateRegisterRequest(role: UserRole.Craftsman, bio: "Expert plumber");

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        capturedUser.Should().NotBeNull();
        capturedUser!.Bio.Should().Be("Expert plumber");
    }

    [Fact]
    public async Task RegisterAsync_AddsCorrectRole()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        var request = CreateRegisterRequest(role: UserRole.Craftsman);

        // Act
        await _sut.RegisterAsync(request);

        // Assert
        _userManagerMock.Verify(
            x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Craftsman"),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ReturnsCorrectFullName()
    {
        // Arrange
        SetupCreateAsyncSuccess();
        var request = CreateRegisterRequest();

        // Act
        var result = await _sut.RegisterAsync(request);

        // Assert
        result.FullName.Should().Be("John Doe");
    }

    // M15: JWT must carry the user's SecurityStamp as a claim so the auth
    // pipeline can reject tokens issued before the latest password change.
    // Without this claim, a stolen access token keeps working for up to 60
    // minutes after the user resets their password.
    [Fact]
    public async Task RegisterAsync_JwtIncludesSecurityStampClaim()
    {
        SetupCreateAsyncSuccess();
        var request = CreateRegisterRequest();
        Guid capturedUserId = Guid.Empty;
        string? capturedStamp = null;
        _userManagerMock
            .Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Callback<ApplicationUser, string>((user, _) =>
            {
                if (user.Id == Guid.Empty) user.Id = Guid.NewGuid();
                capturedUserId = user.Id;
                capturedStamp = user.SecurityStamp;
            })
            .ReturnsAsync(IdentityResult.Success);

        var result = await _sut.RegisterAsync(request);

        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.AccessToken);
        jwt.Claims.Should()
            .Contain(c => c.Type == "ssv" && c.Value == (capturedStamp ?? ""));
    }

    [Fact]
    public async Task RegisterAsync_AdminRole_ThrowsInvalidOperationException()
    {
        var request = CreateRegisterRequest(role: UserRole.Admin);
        var act = () => _sut.RegisterAsync(request);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot self-register as Admin*");
    }

    // --- Login Tests ---

    [Fact]
    public async Task LoginAsync_ValidPhoneCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock
            .Setup(x => x.FindByNameAsync("+995591000000"))
            .ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.CheckPasswordAsync(user, "Password123!"))
            .ReturnsAsync(true);

        var request = new LoginRequest { PhoneOrEmail = "+995591000000", Password = "Password123!" };

        // Act
        var result = await _sut.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task LoginAsync_ValidEmailCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock
            .Setup(x => x.FindByNameAsync("john@example.com"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManagerMock
            .Setup(x => x.FindByEmailAsync("john@example.com"))
            .ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.CheckPasswordAsync(user, "Password123!"))
            .ReturnsAsync(true);

        var request = new LoginRequest { PhoneOrEmail = "john@example.com", Password = "Password123!" };

        // Act
        var result = await _sut.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task LoginAsync_UserNotFound_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        _userManagerMock
            .Setup(x => x.FindByNameAsync(It.IsAny<string>()))
            .ReturnsAsync((ApplicationUser?)null);
        _userManagerMock
            .Setup(x => x.FindByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync((ApplicationUser?)null);

        var request = new LoginRequest { PhoneOrEmail = "unknown@test.com", Password = "pass" };

        // Act
        var act = () => _sut.LoginAsync(request);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*Invalid credentials*");
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock
            .Setup(x => x.FindByNameAsync("+995591000000"))
            .ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.CheckPasswordAsync(user, "WrongPassword"))
            .ReturnsAsync(false);

        var request = new LoginRequest { PhoneOrEmail = "+995591000000", Password = "WrongPassword" };

        // Act
        var act = () => _sut.LoginAsync(request);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_ReturnsTokenInResponse()
    {
        // Arrange
        var user = CreateTestUser();
        _userManagerMock
            .Setup(x => x.FindByNameAsync("+995591000000"))
            .ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.CheckPasswordAsync(user, "Password123!"))
            .ReturnsAsync(true);

        var request = new LoginRequest { PhoneOrEmail = "+995591000000", Password = "Password123!" };

        // Act
        var result = await _sut.LoginAsync(request);

        // Assert
        result.Token.Should().NotBeNullOrWhiteSpace();
        result.Token.Split('.').Should().HaveCount(3, "a JWT token has three segments");
    }

    [Fact]
    public async Task LoginAsync_ReturnsCorrectUserIdAndRole()
    {
        // Arrange
        var user = CreateTestUser(UserRole.Craftsman);
        _userManagerMock
            .Setup(x => x.FindByNameAsync("+995591000000"))
            .ReturnsAsync(user);
        _userManagerMock
            .Setup(x => x.CheckPasswordAsync(user, "Password123!"))
            .ReturnsAsync(true);

        var request = new LoginRequest { PhoneOrEmail = "+995591000000", Password = "Password123!" };

        // Act
        var result = await _sut.LoginAsync(request);

        // Assert
        result.UserId.Should().Be(user.Id);
        result.Role.Should().Be(UserRole.Craftsman);
        result.FullName.Should().Be("John Doe");
    }
}
