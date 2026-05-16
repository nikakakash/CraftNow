using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.DTOs.Auth;
using FluentAssertions;

namespace CraftNow.API.Tests.Validation;

public class AuthDtoValidationTests
{
    private static List<ValidationResult> Validate(object dto)
    {
        var ctx = new ValidationContext(dto);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
        return results;
    }

    // ===== LoginRequest =====

    [Fact]
    public void LoginRequest_Valid_Passes()
    {
        var dto = new LoginRequest { PhoneOrEmail = "test@example.com", Password = "Secret123" };
        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void LoginRequest_MissingPhoneOrEmail_Fails()
    {
        var dto = new LoginRequest { PhoneOrEmail = "", Password = "Secret123" };
        Validate(dto).Should().NotBeEmpty();
    }

    [Fact]
    public void LoginRequest_PhoneOrEmail_Over256_Fails()
    {
        var dto = new LoginRequest { PhoneOrEmail = new string('a', 257), Password = "Secret123" };
        Validate(dto).Should().NotBeEmpty();
    }

    [Fact]
    public void LoginRequest_Password_Over128_Fails()
    {
        var dto = new LoginRequest { PhoneOrEmail = "test@example.com", Password = new string('p', 129) };
        Validate(dto).Should().NotBeEmpty();
    }

    // ===== ForgotPasswordRequest =====

    [Fact]
    public void ForgotPasswordRequest_Valid_Passes()
    {
        var dto = new ForgotPasswordRequest { Email = "test@example.com" };
        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void ForgotPasswordRequest_InvalidEmail_Fails()
    {
        var dto = new ForgotPasswordRequest { Email = "not-an-email" };
        Validate(dto).Should().NotBeEmpty();
    }

    [Fact]
    public void ForgotPasswordRequest_Over256_Fails()
    {
        var dto = new ForgotPasswordRequest { Email = new string('a', 252) + "@a.com" };
        Validate(dto).Should().NotBeEmpty();
    }

    // ===== ResetPasswordRequest =====

    [Fact]
    public void ResetPasswordRequest_Valid_Passes()
    {
        var dto = new ResetPasswordRequest
        {
            Email = "test@example.com",
            Token = "valid-token",
            NewPassword = "NewPass123"
        };
        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void ResetPasswordRequest_PasswordTooShort_Fails()
    {
        var dto = new ResetPasswordRequest
        {
            Email = "test@example.com",
            Token = "valid-token",
            NewPassword = "12345" // 5 chars, min is 6
        };
        Validate(dto).Should().NotBeEmpty();
    }

    [Fact]
    public void ResetPasswordRequest_TokenTooLong_Fails()
    {
        var dto = new ResetPasswordRequest
        {
            Email = "test@example.com",
            Token = new string('t', 2049),
            NewPassword = "NewPass123"
        };
        Validate(dto).Should().NotBeEmpty();
    }

    // ===== RefreshTokenRequest =====

    [Fact]
    public void RefreshTokenRequest_Valid_Passes()
    {
        var dto = new RefreshTokenRequest { RefreshToken = "some-token-value" };
        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void RefreshTokenRequest_Empty_Fails()
    {
        var dto = new RefreshTokenRequest { RefreshToken = "" };
        Validate(dto).Should().NotBeEmpty();
    }

    [Fact]
    public void RefreshTokenRequest_Over512_Fails()
    {
        var dto = new RefreshTokenRequest { RefreshToken = new string('x', 513) };
        Validate(dto).Should().NotBeEmpty();
    }
}
