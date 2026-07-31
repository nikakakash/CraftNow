using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Infrastructure.Validation;

/// <summary>
/// Caps the length of each string in a collection. <see cref="MaxCountAttribute"/> bounds
/// how many entries a list may hold, and <see cref="MaxLengthAttribute"/> bounds a single
/// string — neither bounds the elements of a list, which left
/// <c>List&lt;string&gt;</c> properties like <c>Skills</c> able to carry 20 entries of
/// unlimited size into an unbounded Postgres <c>text[]</c> column.
///
/// Pair the two on any user-supplied string list:
/// <code>[MaxCount(20), MaxElementLength(50)] public List&lt;string&gt;? Skills { get; set; }</code>
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class MaxElementLengthAttribute : ValidationAttribute
{
    public int Max { get; }

    public MaxElementLengthAttribute(int max) : base($"Each entry must be {max} characters or fewer.")
    {
        if (max < 1) throw new ArgumentOutOfRangeException(nameof(max));
        Max = max;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        switch (value)
        {
            case null:
                return ValidationResult.Success;

            case IEnumerable<string?> list:
                foreach (var item in list)
                {
                    if (item is not null && item.Length > Max)
                        return new ValidationResult(ErrorMessage, [validationContext.MemberName!]);
                }
                return ValidationResult.Success;

            default:
                // Mirrors MaxCount/SafeUrl: a misapplied attribute fails loudly rather
                // than silently passing everything through.
                return new ValidationResult(
                    $"[MaxElementLength] can only be applied to IEnumerable<string>, got {value.GetType().Name}.",
                    [validationContext.MemberName!]);
        }
    }
}
