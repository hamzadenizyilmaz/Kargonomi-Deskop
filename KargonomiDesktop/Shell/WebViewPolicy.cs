using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace KargonomiDesktop.Shell;

internal static partial class WebViewPolicy
{
    public const string Origin = "https://kargonomi.example";
    public const string StartPage = Origin + "/index.html";

    public const string ContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; "
        + "connect-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    private static readonly Assembly Resources = typeof(WebViewPolicy).Assembly;

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.Ordinal)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".png"] = "image/png",
        [".svg"] = "image/svg+xml",
        [".woff2"] = "font/woff2",
    };

    public static bool IsTrustedSource(string? source) =>
        Uri.TryCreate(source, UriKind.Absolute, out var uri)
        && uri.GetLeftPart(UriPartial.Authority).Equals(Origin, StringComparison.Ordinal)
        && uri.AbsolutePath is "/index.html";

    public static (Stream Content, string ContentType)? Resolve(string requestUri, string method, bool dark, Func<string, int, byte[]?> barcodePage)
    {
        if (method != "GET" || !Uri.TryCreate(requestUri, UriKind.Absolute, out var uri)
            || !uri.GetLeftPart(UriPartial.Authority).Equals(Origin, StringComparison.Ordinal))
        {
            return null;
        }

        if (BarcodeRegex().Match(uri.AbsolutePath) is { Success: true } match)
        {
            var page = barcodePage(match.Groups[1].Value, int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
            return page is null ? null : (new MemoryStream(page, writable: false), "image/png");
        }

        if (!ContentTypes.TryGetValue(Path.GetExtension(uri.AbsolutePath), out var type) || Resources.GetManifestResourceStream("ui" + uri.AbsolutePath) is not { } content)
            return null;
        if (uri.AbsolutePath != "/index.html")
            return (content, type);

        using var reader = new StreamReader(content);
        var html = reader.ReadToEnd().Replace("<html lang=\"tr\">", $"<html lang=\"tr\" data-theme=\"{ThemeName(dark)}\">", StringComparison.Ordinal);
        return (new MemoryStream(Encoding.UTF8.GetBytes(html), writable: false), type);
    }

    public static string ThemeScript(bool dark) => $"document.documentElement.dataset.theme='{ThemeName(dark)}'";

    private static string ThemeName(bool dark) => dark ? "dark" : "light";

    public static string Headers(string contentType) => string.Join("\r\n",
        $"Content-Type: {contentType}",
        $"Content-Security-Policy: {ContentSecurityPolicy}",
        "X-Content-Type-Options: nosniff",
        "Referrer-Policy: no-referrer",
        "Cross-Origin-Opener-Policy: same-origin",
        "Permissions-Policy: camera=(), microphone=(), geolocation=(), clipboard-read=()",
        "Cache-Control: no-store");

    [GeneratedRegex("^/barcode/([0-9a-f]{32})/([0-9]{1,3})[.]png\\z", RegexOptions.CultureInvariant)]
    private static partial Regex BarcodeRegex();
}
