using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;

namespace CraftNow.API.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_Success_ReturnsOkWithAuthResponse()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "+995555123456",
            Password = "password123",
            Role = UserRole.Customer
        };
        var expectedResponse = new AuthResponse
        {
            UserId = Guid.NewGuid(),
            FullName = "John Doe",
            Role = UserRole.Customer,
            Token = "test-token"
        };
        _authServiceMock.Setup(s => s.RegisterAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.Register(request, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(expectedResponse);
    }

    [Fact]
    public async Task Register_InvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FirstName = "John",
            LastName = "Doe",
            PhoneNumber = "+995555123456",
            Password = "password123",
            Role = UserRole.Customer
        };
        _authServiceMock.Setup(s => s.RegisterAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("User already exists"));

        // Act
        var result = await _controller.Register(request, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Register_CallsServiceWithCorrectRequest()
    {
        // Arrange
        var request = new RegisterRequest
        {
            FirstName = "Jane",
            LastName = "Smith",
            PhoneNumber = "+995555654321",
            Password = "secure123",
            Role = UserRole.Craftsman
        };
        _authServiceMock.Setup(s => s.RegisterAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthResponse());

        // Act
        await _controller.Register(request, CancellationToken.None);

        // Assert
        _authServiceMock.Verify(s => s.RegisterAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_Success_ReturnsOkWithAuthResponse()
    {
        // Arrange
        var request = new LoginRequest
        {
            PhoneOrEmail = "+995555123456",
            Password = "password123"
        };
        var expectedResponse = new AuthResponse
        {
            UserId = Guid.NewGuid(),
            FullName = "John Doe",
            Role = UserRole.Customer,
            Token = "login-token"
        };
        _authServiceMock.Setup(s => s.LoginAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(expectedResponse);
    }

    [Fact]
    public async Task Login_UnauthorizedAccessException_ReturnsUnauthorized()
    {
        // Arrange
        var request = new LoginRequest
        {
            PhoneOrEmail = "+995555123456",
            Password = "wrong-password"
        };
        _authServiceMock.Setup(s => s.LoginAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.Login(request, CancellationToken.None);

        // Assert
        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Login_CallsServiceWithCorrectRequest()
    {
        // Arrange
        var request = new LoginRequest
        {
            PhoneOrEmail = "test@example.com",
            Password = "password123"
        };
        _authServiceMock.Setup(s => s.LoginAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthResponse());

        // Act
        await _controller.Login(request, CancellationToken.None);

        // Assert
        _authServiceMock.Verify(s => s.LoginAsync(request, It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
