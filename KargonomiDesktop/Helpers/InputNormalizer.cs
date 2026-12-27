using System.Globalization;

namespace KargonomiDesktop.Helpers;

public static class InputNormalizer
{
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string Phone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        // Harfler kalır, doğrulama reddeder.
        var compact = string.Concat(value.Where(c => c is not (' ' or '(' or ')' or '-' or '.' or '/')));
        if (compact.StartsWith("+90", StringComparison.Ordinal))
            compact = compact[3..];
        else if (compact.Length == 12 && compact.StartsWith("90", StringComparison.Ordinal))
            compact = compact[2..];
        return compact.Length == 11 && compact[0] == '0' ? compact[1..] : compact;
    }

    public static bool TryDecimal(string? value, out decimal result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;
        var text = value.Trim();
        if (text.Contains(',', StringComparison.Ordinal) && text.Contains('.', StringComparison.Ordinal))
            return false;
        return decimal.TryParse(
            text.Replace(',', '.'),
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out result);
    }

    public static bool IsAsciiDigits(string value) => value.Length > 0 && value.All(char.IsAsciiDigit);
}
