using System.Text.RegularExpressions;

namespace KargonomiDesktop.Logging;

public static partial class LogRedactor
{
    public static string Redact(string value)
    {
        value = BearerRegex().Replace(value, "Bearer [gizli]");
        value = SecretRegex().Replace(value, "$1=[gizli]");
        value = EmailRegex().Replace(value, "[e-posta]");
        value = PhoneRegex().Replace(value, "[telefon]");
        value = IdentityRegex().Replace(value, "[numara]");
        return UserPathRegex().Replace(value, "$1[kullanıcı]");
    }

    [GeneratedRegex(@"Bearer\s+[^\s""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BearerRegex();

    [GeneratedRegex(@"\b(api[_-]?key|token|secret|password|authorization)\b[""']?\s*[=:]\s*[""']?[^\s""',}]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SecretRegex();

    [GeneratedRegex(@"[^\s@<>""'=:,;(]+@[^\s@<>""',;)]+\.[^\s@<>""',;)]+", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<![\w-])(?:\+?90[\s-]?|0)?\(?5\d{2}\)?[\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"(?<![\w-])\d{10,11}(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex IdentityRegex();

    [GeneratedRegex(@"([A-Za-z]:\\Users\\)[^\\\s""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserPathRegex();
}
