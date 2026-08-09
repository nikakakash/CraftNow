using System.ComponentModel.DataAnnotations;
using CraftNow.API.Models.DTOs.Booking;
using CraftNow.API.Models.DTOs.JobRequest;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.DTOs.Review;
using CraftNow.API.Models.Enums;
using FluentAssertions;

namespace CraftNow.API.Tests.Validation;

/// <summary>
/// Boundary and hostile-input tests for the customer-facing write DTOs.
///
/// Every case here corresponds to a payload in
/// <c>tests/payloads/hostile-strings.json</c>, which the live-API seeder
/// (<c>tests/stress/seed-hostile.mjs</c>) posts at a running instance. These
/// tests are the fast, offline half of that pair: they pin the contract so a
/// regression fails in CI rather than at the next manual stress run.
///
/// Several of these encode defects the sweep actually found — see
/// docs/stress-test.md for the dated findings table.
/// </summary>
public class HostileInputValidationTests
{
    private static List<ValidationResult> Validate(object dto)
    {
        var ctx = new ValidationContext(dto);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, ctx, results, validateAllProperties: true);
        return results;
    }

    private static CreateJobRequestDto ValidJob() => new()
    {
        TradeType = TradeType.Plumber,
        Description = "Leaking tap in the kitchen, needs a new cartridge.",
        Budget = 150,
        Address = "Saburtalo, Tbilisi",
        Urgency = UrgencyLevel.Flexible,
        ContactPhone = "+995591000000",
    };

    // ── Length boundaries ────────────────────────────────────────────────

    [Fact]
    public void CreateJobRequest_DescriptionAtMaxLength_IsValid()
    {
        // 2000 is the documented cap; an off-by-one here silently rejects
        // legitimate long descriptions, which is the failure nobody reports.
        var dto = ValidJob();
        dto.Description = new string('a', 2000);

        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void CreateJobRequest_DescriptionOverMaxLength_IsInvalid()
    {
        var dto = ValidJob();
        dto.Description = new string('a', 2001);

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.Description)));
    }

    [Fact]
    public void CreateJobRequest_UnbrokenMaxLengthDescription_IsValid()
    {
        // The /jobs layout bug: 2000 characters with no whitespace is a
        // perfectly legal payload, because nothing requires a break
        // opportunity. The API must keep accepting it — the fix belongs in
        // CSS (.ugc-text), not in a validation rule that would reject
        // legitimate long words. This test exists to stop anyone "fixing"
        // the layout bug by banning the input.
        var dto = ValidJob();
        dto.Description = string.Concat(Enumerable.Repeat("Lorem", 400));

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\t")]
    [InlineData("\n\n\n")]
    public void CreateJobRequest_BlankDescription_IsInvalid(string blank)
    {
        // Whitespace-only passes a naive null/empty check but renders as an
        // empty card. [Required] treats it as missing, which is what we want.
        var dto = ValidJob();
        dto.Description = blank;

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.Description)));
    }

    // ── Control characters ───────────────────────────────────────────────

    [Fact]
    public void CreateJobRequest_DescriptionWithNullByte_IsInvalid()
    {
        // Regression: a NUL used to pass DTO validation, reach EF, and blow up
        // in Npgsql on the way to a Postgres `text` column — the caller got a
        // bare 500 for what is plainly a bad request.
        var dto = ValidJob();
        dto.Description = "leaking tap \0 .jpg";

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.Description)));
    }

    [Theory]
    [InlineData('\u0000')] // NUL - the one that produced a 500
    [InlineData('\u0008')] // backspace
    [InlineData('\u001B')] // escape
    [InlineData('\u007F')] // delete
    public void CreateJobRequest_DescriptionWithControlCharacter_IsInvalid(char control)
    {
        var dto = ValidJob();
        dto.Description = $"tap{control}repair";

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.Description)));
    }

    [Fact]
    public void CreateJobRequest_DescriptionWithNewlinesAndTabs_IsValid()
    {
        // Multi-line descriptions are legitimate — the control-character guard
        // must not become a "no paragraphs" rule.
        var dto = ValidJob();
        dto.Description = "Line one\r\nLine two\n\tIndented detail";

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Fix my sink ‮gnihtemos yap em ekam‬ now")]        // RTL override
    [InlineData("p​l​u​m​ber")]                          // zero-width spaces
    [InlineData("s̸҉ink l͙eak")]                              // combining marks
    [InlineData("გამარჯობა")]   // Georgian
    [InlineData("\U0001F468‍\U0001F469‍\U0001F467 plumber")]       // ZWJ family emoji
    public void CreateJobRequest_DescriptionWithLegitimateUnicode_IsValid(string text)
    {
        // These are rendering/moderation concerns, not data-layer ones.
        // Postgres stores them fine and banning them would break Georgian and
        // Russian text, so validation must let them through.
        var dto = ValidJob();
        dto.Description = text;

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData("<script>alert(document.cookie)</script>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("\"><svg onload=alert(1)>")]
    [InlineData("'; DROP TABLE \"JobRequests\"; --")]
    [InlineData("${7*7} {{7*7}} #{7*7}")]
    public void CreateJobRequest_DescriptionWithInjectionPayload_IsValid(string payload)
    {
        // Deliberately accepted, not rejected. React escapes on render and EF
        // parameterises on write, so these are inert text. Blocking them at the
        // DTO would be security theatre that breaks anyone legitimately writing
        // about code or quoting a price with a "$".
        var dto = ValidJob();
        dto.Description = payload;

        Validate(dto).Should().BeEmpty();
    }

    // ── Georgian phone contract ──────────────────────────────────────────

    [Theory]
    [InlineData("+995591000000")]
    [InlineData("+995555100001")]
    public void CreateJobRequest_ValidGeorgianPhone_IsValid(string phone)
    {
        var dto = ValidJob();
        dto.ContactPhone = phone;

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData("+99559100000")]        // 8 national digits
    [InlineData("+9955910000000")]      // 10 national digits
    [InlineData("995591000000")]        // missing +
    [InlineData("+7591000000")]         // wrong country code
    [InlineData("+995ABCDEFGHI")]       // right shape, letters
    [InlineData("+995٥٩١٠٠٠٠٠٠")] // Arabic-Indic digits
    [InlineData("+995 591 00 00 00")]   // spaces — clients must normalise before sending
    public void CreateJobRequest_MalformedPhone_IsInvalid(string phone)
    {
        // Regression: ContactPhone carried only [MaxLength(20)], so all of
        // these were stored. That number is what a craftsman spends 2-6 coins
        // to unlock on accept — a malformed one means coins spent on a lead
        // that cannot be called.
        var dto = ValidJob();
        dto.ContactPhone = phone;

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.ContactPhone)));
    }

    [Fact]
    public void CreateJobRequest_NoPhone_IsValid()
    {
        // ContactPhone is optional — the guard must not make it mandatory.
        var dto = ValidJob();
        dto.ContactPhone = null;

        Validate(dto).Should().BeEmpty();
    }

    // ── Budget boundaries (these decide the coin tier) ───────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    [InlineData(100)]
    [InlineData(799)]
    [InlineData(800)]
    [InlineData(999_999)]
    public void CreateJobRequest_BudgetInRange_IsValid(int budget)
    {
        var dto = ValidJob();
        dto.Budget = budget;

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1_000_000)]
    public void CreateJobRequest_BudgetOutOfRange_IsInvalid(int budget)
    {
        // A negative budget would feed CreditService.CalculateUnlockCost and
        // has no sensible tier; the upper cap keeps a 10^12 GEL headline out
        // of the list view.
        var dto = ValidJob();
        dto.Budget = budget;

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateJobRequestDto.Budget)));
    }

    // ── Same contracts on the booking path ───────────────────────────────

    private static CreateBookingRequest ValidBooking() => new()
    {
        CraftsmanId = Guid.NewGuid(),
        TradeType = TradeType.Plumber,
        Description = "Install a new mixer tap.",
        PreferredDate = DateTimeOffset.UtcNow.AddDays(2),
        Address = "Vake, Tbilisi",
        ContactPhone = "+995591000000",
    };

    [Fact]
    public void CreateBooking_DescriptionWithNullByte_IsInvalid()
    {
        var dto = ValidBooking();
        dto.Description = "install \0 tap";

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateBookingRequest.Description)));
    }

    [Theory]
    [InlineData("+7591000000")]
    [InlineData("995591000000")]
    [InlineData("+995ABCDEFGHI")]
    public void CreateBooking_MalformedPhone_IsInvalid(string phone)
    {
        // CreateBookingRequest used [Phone], which accepts all of these.
        var dto = ValidBooking();
        dto.ContactPhone = phone;

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateBookingRequest.ContactPhone)));
    }

    [Fact]
    public void CreateBooking_ValidGeorgianPhone_IsValid()
    {
        Validate(ValidBooking()).Should().BeEmpty();
    }

    // ── Messages and reviews ─────────────────────────────────────────────

    [Fact]
    public void SendMessage_ContentWithNullByte_IsInvalid()
    {
        var dto = new SendMessageRequest { RecipientId = Guid.NewGuid(), Content = "hi \0 there" };

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(SendMessageRequest.Content)));
    }

    [Fact]
    public void SendMessage_MultilineContent_IsValid()
    {
        var dto = new SendMessageRequest
        {
            RecipientId = Guid.NewGuid(),
            Content = "Hello\r\n\r\nCan you come Tuesday?",
        };

        Validate(dto).Should().BeEmpty();
    }

    [Fact]
    public void CreateReview_CommentWithNullByte_IsInvalid()
    {
        var dto = new CreateReviewRequest { Rating = 5, Comment = "great \0 work" };

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateReviewRequest.Comment)));
    }

    [Fact]
    public void CreateReview_UnbrokenLongComment_IsValid()
    {
        var dto = new CreateReviewRequest { Rating = 5, Comment = new string('x', 2000) };

        Validate(dto).Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void CreateReview_RatingOutOfRange_IsInvalid(int rating)
    {
        var dto = new CreateReviewRequest { Rating = rating };

        Validate(dto).Should()
            .Contain(r => r.MemberNames.Contains(nameof(CreateReviewRequest.Rating)));
    }
}
