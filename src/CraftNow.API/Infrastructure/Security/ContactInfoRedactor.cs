using System.Text.RegularExpressions;

namespace CraftNow.API.Infrastructure.Security;

/// <summary>
/// Anti-bypass content filter. Masks anything in free text that could be used to
/// move a deal off-platform before the offer is accepted: phone numbers, emails,
/// URLs, and @social handles. Applied to job descriptions and bid messages shown
/// to the other party pre-deal.
///
/// Deliberately conservative — it favours masking a borderline string over leaking
/// a real contact. Tune the patterns if false positives become a problem.
/// </summary>
public static partial class ContactInfoRedactor
{
    private const string Mask = "[hidden]";

    // Email first so the local-part/domain isn't half-eaten by the phone pattern.
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(https?://|www\.)\S+", RegexOptions.Compiled | RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    // 7+ digit runs allowing +, spaces, dashes, parentheses between them.
    [GeneratedRegex(@"\+?\d[\d\s\-()]{5,}\d", RegexOptions.Compiled)]
    private static partial Regex PhoneRegex();

    // @handle not preceded by a word char (so it doesn't fire mid-email — emails are masked first anyway).
    [GeneratedRegex(@"(?<![A-Za-z0-9])@[A-Za-z0-9_.]{2,}", RegexOptions.Compiled)]
    private static partial Regex SocialRegex();

    public static string Redact(string? input)
    {
        if (string.IsNullOrEmpty(input)) return input ?? string.Empty;
        var s = EmailRegex().Replace(input, Mask);
        s = UrlRegex().Replace(s, Mask);
        s = PhoneRegex().Replace(s, Mask);
        s = SocialRegex().Replace(s, Mask);
        return s;
    }
}
