using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using CraftNow.API.Models.DTOs.Auth;

namespace CraftNow.API.Tests.Validation;

/// <summary>
/// H9 — verifies that the <c>[SafeUrl]</c> validator on <see cref="UpdateProfileRequest"/>
/// rejects dangerous URL schemes on both the single <c>ProfilePhotoUrl</c> property
/// and each element of the <c>PortfolioUrls</c> list.
/// </summary>
public class SafeUrlValidationTests
{
    private static List<ValidationResult> Validate(UpdateProfileRequest request)
    {
        var ctx = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, ctx, results, validateAllProperties: true);
        return results;
    }

    // --- ProfilePhotoUrl ---

    [Theory]
    [InlineData("https://images.unsplash.com/photo-1234.jpg")]
    [InlineData("http://localhost:5000/uploads/profiles/a.jpg")]
    [InlineData("/uploads/profiles/a.jpg")]
    [InlineData(null)]
    [InlineData("")]
    public void ProfilePhotoUrl_SafeValue_IsValid(string? url)
    {
        var request = new UpdateProfileRequest { ProfilePhotoUrl = url };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.ProfilePhotoUrl)));
    }

    [Theory]
    [InlineData("javascript:alert('xss')")]
    [InlineData("JAVASCRIPT:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox")]
    [InlineData("file:///etc/passwd")]
    [InlineData("//evil.com/harvest")]
    [InlineData("/some/relative/path")] // not under /uploads/
    [InlineData("not a url at all")]
    public void ProfilePhotoUrl_UnsafeValue_IsInvalid(string url)
    {
        var request = new UpdateProfileRequest { ProfilePhotoUrl = url };

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.ProfilePhotoUrl)));
    }

    // --- PortfolioUrls (list) ---

    [Fact]
    public void PortfolioUrls_AllSafe_IsValid()
    {
        var request = new UpdateProfileRequest
        {
            PortfolioUrls = new List<string>
            {
                "/uploads/portfolio/1.jpg",
                "https://images.unsplash.com/photo-1234.jpg",
            },
        };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.PortfolioUrls)));
    }

    [Fact]
    public void PortfolioUrls_ContainsUnsafeEntry_IsInvalid()
    {
        var request = new UpdateProfileRequest
        {
            PortfolioUrls = new List<string>
            {
                "/uploads/portfolio/good.jpg",
                "javascript:alert(1)", // one bad element is enough
            },
        };

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.PortfolioUrls)));
    }

    [Fact]
    public void PortfolioUrls_Null_IsValid()
    {
        var request = new UpdateProfileRequest { PortfolioUrls = null };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.PortfolioUrls)));
    }
}
