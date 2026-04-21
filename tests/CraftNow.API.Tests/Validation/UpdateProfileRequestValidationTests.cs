using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using CraftNow.API.Models.DTOs.Auth;

namespace CraftNow.API.Tests.Validation;

/// <summary>
/// DTO-level validation tests for the <see cref="UpdateProfileRequest.HourlyRate"/>
/// field. The hourly rate is craftsman-set and displayed publicly, so the API
/// has to reject garbage input (negative, absurdly large) at the DTO layer
/// rather than letting it land in the DB or a public-facing card.
/// </summary>
public class UpdateProfileRequestValidationTests
{
    private static List<ValidationResult> Validate(UpdateProfileRequest request)
    {
        var ctx = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, ctx, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void UpdateProfileRequest_WithNullHourlyRate_IsValid()
    {
        // Null = leave existing value alone. Every PATCH call that doesn't
        // touch the rate field should pass with no complaint.
        var request = new UpdateProfileRequest { HourlyRate = null };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.HourlyRate)));
    }

    [Fact]
    public void UpdateProfileRequest_WithReasonableHourlyRate_IsValid()
    {
        var request = new UpdateProfileRequest { HourlyRate = 55m };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.HourlyRate)));
    }

    [Fact]
    public void UpdateProfileRequest_WithZeroHourlyRate_IsValid()
    {
        // Zero is a legitimate "free estimate" price point. Negative is not.
        var request = new UpdateProfileRequest { HourlyRate = 0m };

        var results = Validate(request);

        results.Should()
            .NotContain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.HourlyRate)));
    }

    [Fact]
    public void UpdateProfileRequest_WithNegativeHourlyRate_IsInvalid()
    {
        var request = new UpdateProfileRequest { HourlyRate = -10m };

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.HourlyRate)));
    }

    [Fact]
    public void UpdateProfileRequest_WithExcessiveHourlyRate_IsInvalid()
    {
        // 10,000 GEL/hr is an absurd upper bound — a Tbilisi master plumber
        // peaks around 150-200/hr, so four-digit is already past sanity.
        var request = new UpdateProfileRequest { HourlyRate = 15000m };

        var results = Validate(request);

        results.Should()
            .Contain(r => r.MemberNames.Contains(nameof(UpdateProfileRequest.HourlyRate)));
    }
}
