using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Infrastructure.Validation;

/// <summary>
/// M1 — caps collection length at the DTO layer. DataAnnotations' built-in
/// <see cref="MaxLengthAttribute"/> only covers strings, so arrays/lists of
/// uploads or portfolio URLs can't use it. Apply this to any <c>List&lt;T&gt;?</c>
/// property to bound the count.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class MaxCountAttribute : ValidationAttribute
{
    public int Max { get; }

    public MaxCountAttribute(int max) : base($"Collection cannot exceed {max} items.")
    {
        if (max < 0) throw new ArgumentOutOfRangeException(nameof(max));
        Max = max;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null) return ValidationResult.Success;
        if (value is ICollection c)
        {
            return c.Count <= Max
                ? ValidationResult.Success
                : new ValidationResult(ErrorMessage, [validationContext.MemberName!]);
        }
        // Shouldn't apply to non-collection types; fail loudly rather than silently allow.
        return new ValidationResult(
            $"[MaxCount] can only be applied to ICollection, got {value.GetType().Name}.",
            [validationContext.MemberName!]);
    }
}
