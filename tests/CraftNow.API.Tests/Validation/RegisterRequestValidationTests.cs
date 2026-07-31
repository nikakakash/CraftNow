using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using CraftNow.API.Models.DTOs.Auth;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Tests.Validation;

/// <summary>
/// DTO-level validation tests for <see cref="RegisterRequest"/>. These exercise
/// DataAnnotations directly (the same validation ASP.NET runs in the pipeline
/// before the controller action fires), so we can assert shape contracts
/// without standing up the full request stack.
/// </summary>
public class RegisterRequestValidationTests
{
    private static List<ValidationResult> Validate(RegisterRequest request)
    {
        var ctx = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, ctx, results, validateAllProperties: true);
        return results;
    }

    private static RegisterRequest Valid(string? email = "john@example.com") => new()
    {
        FirstName = "John",
        LastName = "Doe",
        PhoneNumber = "+995591000000",
        Email = email!,
        Password = "Password123!",
        Role = UserRole.Customer,
    };

    [Fact]
    public void RegisterRequest_WithValidFields_IsValid()
    {
        var request = Valid();

        var results = Validate(request);

        results.Should().BeEmpty();
    }

    [Fact]
    public void RegisterRequest_WithMissingEmail_IsInvalid()
    {
        // Contract: email is required because every downstream email flow
        // (password reset, booking/verification notifications, marketing)
        // silently no-ops for users without an email. Making it required at
        // the DTO prevents new users from landing in that broken state.
        var request = Valid();
        request.Email = null;

        var results = Validate(request);

        results.Should()
            .ContainSingle(r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
    }

    [Fact]
    public void RegisterRequest_WithEmptyEmail_IsInvalid()
    {
        var request = Valid();
        request.Email = string.Empty;

        var results = Validate(request);

        results.Should()
            .ContainSingle(r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
    }

    [Fact]
    public void RegisterRequest_WithMalformedEmail_IsInvalid()
    {
        var request = Valid();
        request.Email = "not-an-email";

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(RegisterRequest.Email)));
    }

    // ── SafeUrl boundary tests (security hardening) ──────────────────────

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:MsgBox(1)")]
    [InlineData("//evil.com/payload.jpg")]
    public void RegisterRequest_WithMaliciousPortfolioUrl_IsInvalid(string maliciousUrl)
    {
        var request = Valid();
        request.Role = UserRole.Craftsman;
        request.PortfolioUrls = [maliciousUrl];

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(RegisterRequest.PortfolioUrls)));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/svg+xml,<svg onload=alert(1)>")]
    public void RegisterRequest_WithMaliciousProfilePhotoUrl_IsInvalid(string maliciousUrl)
    {
        var request = Valid();
        request.ProfilePhotoUrl = maliciousUrl;

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(RegisterRequest.ProfilePhotoUrl)));
    }

    [Fact]
    public void RegisterRequest_WithSafePortfolioUrls_IsValid()
    {
        var request = Valid();
        request.Role = UserRole.Craftsman;
        request.PortfolioUrls = ["/uploads/portfolio/abc.jpg", "https://cdn.example.com/photo.jpg"];

        var results = Validate(request);

        results.Should().BeEmpty();
    }

    [Fact]
    public void RegisterRequest_WithOverlongSkillEntry_IsInvalid()
    {
        // MaxCount bounded how MANY skills, never how long each one was — so 20 entries
        // of unlimited size still reached an unbounded Postgres text[] column.
        var request = Valid();
        request.Role = UserRole.Craftsman;
        request.Skills = ["plumbing", new string('x', 51)];

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(RegisterRequest.Skills)));
    }

    [Fact]
    public void RegisterRequest_WithSkillAtLengthLimit_IsValid()
    {
        var request = Valid();
        request.Role = UserRole.Craftsman;
        request.Skills = [new string('x', 50)];

        var results = Validate(request);

        results.Should().BeEmpty();
    }

    [Fact]
    public void RegisterRequest_WithTooManySkills_IsInvalid()
    {
        var request = Valid();
        request.Role = UserRole.Craftsman;
        request.Skills = Enumerable.Range(0, 21).Select(i => $"skill{i}").ToList();

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(RegisterRequest.Skills)));
    }
}
