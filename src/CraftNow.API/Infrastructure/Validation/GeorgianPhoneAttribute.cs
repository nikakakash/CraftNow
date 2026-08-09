using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Infrastructure.Validation;

/// <summary>
/// Validates a Georgian mobile number: a literal <c>+995</c> followed by exactly
/// nine ASCII digits (e.g. <c>+995591000000</c>).
/// <para>
/// Null/empty passes — combine with <see cref="RequiredAttribute"/> where the
/// field is mandatory.
/// </para>
///
/// <para><b>Why this exists.</b> The <c>ContactPhone</c> on a job request and a
/// booking carried only <c>[MaxLength(20)]</c>. Every client prepends <c>+995</c>
/// and caps input at nine digits, but that is browser-side only: the API happily
/// stored <c>+7591000000</c>, <c>995591000000</c>, <c>+995ABCDEFGHI</c> and
/// Arabic-Indic digits when posted directly. That phone number is precisely what
/// a craftsman spends 2–6 coins to unlock on accept, so a malformed one means
/// coins spent on a lead that cannot be called. Found by the hostile-input sweep
/// — see docs/stress-test.md.</para>
///
/// <para><b>Why not <c>[Phone]</c>.</b> DataAnnotations' <c>PhoneAttribute</c>
/// accepts almost any punctuation-and-digits shape, including all of the values
/// listed above. It is too permissive to express a single-country contract.</para>
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class GeorgianPhoneAttribute : ValidationAttribute
{
    private const string Prefix = "+995";
    private const int NationalDigits = 9;

    public GeorgianPhoneAttribute()
        : base("Phone must be a Georgian number: +995 followed by 9 digits.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null) return ValidationResult.Success;

        if (value is not string s)
        {
            return new ValidationResult(
                $"[GeorgianPhone] can only be applied to string properties, got {value.GetType().Name}.",
                [validationContext.MemberName!]);
        }

        if (string.IsNullOrWhiteSpace(s)) return ValidationResult.Success;

        return IsGeorgianMobile(s)
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage, [validationContext.MemberName!]);
    }

    private static bool IsGeorgianMobile(string phone)
    {
        if (phone.Length != Prefix.Length + NationalDigits) return false;
        if (!phone.StartsWith(Prefix, StringComparison.Ordinal)) return false;

        // Deliberately ASCII-only rather than char.IsDigit: IsDigit returns true
        // for Arabic-Indic (٠-٩), Devanagari and other Unicode decimal digits,
        // which look plausible and are useless to dial.
        for (var i = Prefix.Length; i < phone.Length; i++)
        {
            if (phone[i] is < '0' or > '9') return false;
        }

        return true;
    }
}
