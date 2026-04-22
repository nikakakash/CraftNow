using System.ComponentModel.DataAnnotations;

namespace CraftNow.API.Infrastructure.Validation;

/// <summary>
/// H9 — rejects URLs with dangerous schemes when used on DTO string properties.
/// Accepts:
///   * null / empty (combine with <see cref="RequiredAttribute"/> if the field is mandatory)
///   * relative paths starting with <c>/uploads/</c> (our own file-server routes)
///   * absolute <c>http://</c> and <c>https://</c> URLs
/// Rejects anything else — specifically <c>javascript:</c>, <c>data:</c>,
/// <c>vbscript:</c>, <c>file:</c>, protocol-relative (<c>//evil.com</c>),
/// and malformed URI strings.
///
/// Applies to plain <c>string?</c> properties and to <c>List&lt;string&gt;?</c>
/// — the latter validates each element.
///
/// Why: <c>ProfilePhotoUrl</c> and portfolio URLs flow straight into <c>&lt;img src&gt;</c>
/// and sometimes <c>&lt;a href&gt;</c> on the frontend. Without this guard a
/// craftsman could PATCH their profile with <c>javascript:alert(1)</c> and land
/// an XSS on anyone who clicks the linked photo.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class SafeUrlAttribute : ValidationAttribute
{
    public SafeUrlAttribute()
        : base("One or more URLs use a disallowed scheme. Only http(s) and /uploads/ paths are accepted.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        switch (value)
        {
            case null:
                return ValidationResult.Success;

            case string s:
                return IsSafe(s)
                    ? ValidationResult.Success
                    : new ValidationResult(ErrorMessage, [validationContext.MemberName!]);

            case IEnumerable<string?> list:
                foreach (var item in list)
                {
                    if (!IsSafe(item))
                        return new ValidationResult(ErrorMessage, [validationContext.MemberName!]);
                }
                return ValidationResult.Success;

            default:
                // Unknown type slipped through — better to reject than silently allow.
                return new ValidationResult(
                    $"[SafeUrl] can only be applied to string or IEnumerable<string>, got {value.GetType().Name}.",
                    [validationContext.MemberName!]);
        }
    }

    private static bool IsSafe(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true; // empty slot in a list is fine

        // Protocol-relative URLs (//evil.com) escape the origin — reject.
        if (url.StartsWith("//", StringComparison.Ordinal)) return false;

        // Our own upload paths.
        if (url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)) return true;

        // Any other relative path is suspicious for an image URL slot.
        if (url.StartsWith('/')) return false;

        // Absolute URL: must parse and be http(s) only.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }
}
