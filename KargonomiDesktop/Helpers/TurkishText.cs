using System.Globalization;
using System.Text;

namespace KargonomiDesktop.Helpers;

public static class TurkishText
{
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("tr-TR");

    public static StringComparer Comparer { get; } = StringComparer.Create(Culture, ignoreCase: true);

    public static string Fold(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(character is 'I' or 'ı' ? 'i' : char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    public static bool Contains(string? text, string? needle) =>
        Fold(text).Contains(Fold(needle), StringComparison.Ordinal);
}
