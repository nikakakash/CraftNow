using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Infrastructure.Validation;

/// <summary>
/// Rejects C0 control characters in free-text fields, allowing only tab,
/// carriage return and line feed (which are legitimate in a multi-line
/// description or message).
///
/// <para><b>Why this exists.</b> A description containing <c>U+0000</c> passed
/// DTO validation, reached EF, and Npgsql threw on the way to a Postgres
/// <c>text</c> column — which cannot store a NUL at all. The caller got a bare
/// <c>500 "An unexpected error occurred"</c> for what is plainly a bad request.
/// A 5xx here is also noise in exactly the place you want a clean signal: it is
/// indistinguishable from a real outage in logs and alerting. Found by the
/// hostile-input sweep — see docs/stress-test.md.</para>
///
/// <para>The other C0 characters (backspace, form feed, escape, …) have no
/// meaning in user prose and are a nuisance in logs, CSV exports and email
/// bodies, so they go the same way.</para>
///
/// <para>Deliberately NOT rejected: <c>U+202E</c> (RTL override), zero-width
/// spaces and combining marks. Those are legitimate Unicode that Postgres
/// stores fine; they are a rendering and moderation concern, not a data-layer
/// one, and blanket-banning them would break legitimate Georgian and Russian
/// text.</para>
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class NoControlCharactersAttribute : ValidationAttribute
{
    public NoControlCharactersAttribute()
        : base("Field contains control characters that are not allowed.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null) return ValidationResult.Success;

        if (value is not string s)
        {
            return new ValidationResult(
                $"[NoControlCharacters] can only be applied to string properties, got {value.GetType().Name}.",
                [validationContext.MemberName!]);
        }

        foreach (var c in s)
        {
            if (c is '\t' or '\r' or '\n') continue;

            // C0 range plus DEL. C1 (U+0080–U+009F) is left alone: those code
            // points are legal characters in modern Unicode text and Postgres
            // stores them without complaint.
            if (c < 0x20 || c == 0x7F)
            {
                return new ValidationResult(ErrorMessage, [validationContext.MemberName!]);
            }
        }

        return ValidationResult.Success;
    }
}
