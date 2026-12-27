using System.Globalization;
using System.Text;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;

namespace KargonomiDesktop.Services;

public sealed class DiagnosticsService(
    IRequestMonitor monitor,
    IRuntimeInfo runtime,
    ICredentialVault vault,
    INetworkStatus network,
    ILogStore logs,
    IDesktopShell shell,
    IFileWriter files,
    TimeProvider time)
{
    public DiagnosticsView Get() => new()
    {
        AppVersion = runtime.AppVersion,
        DotNetVersion = runtime.DotNetVersion,
        WebViewVersion = runtime.WebViewVersion,
        OsVersion = runtime.OsVersion,
        ApiHost = runtime.ApiHost,
        Credential = vault.State,
        LastSuccessAt = monitor.LastSuccessAt,
        LastLatencyMs = monitor.LastLatencyMs,
        LastErrorCode = monitor.LastErrorCode,
        LastErrorAt = monitor.LastErrorAt,
        NetworkAvailable = network.IsAvailable,
        LogSizeBytes = logs.SizeBytes,
        Requests = [.. monitor.Recent.OrderByDescending(item => item.At).Take(100)],
    };

    public void CopyReport() => shell.CopyText(BuildReport());

    public async Task<SaveView> SaveReportAsync(CancellationToken cancellationToken)
    {
        var stamp = time.GetLocalNow().ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
        var path = await shell.PickSavePathAsync($"kargonomi-tanilama-{stamp}.txt", "Metin", "txt").ConfigureAwait(false);
        if (path is null)
            return new SaveView(false, null);
        await files.WriteAsync(path, Encoding.UTF8.GetBytes(BuildReport()), cancellationToken).ConfigureAwait(false);
        return new SaveView(true, Path.GetFileName(path));
    }

    internal string BuildReport()
    {
        var view = Get();
        var builder = new StringBuilder();
        void Line(string name, object? value) =>
            builder.Append(name).Append(": ").AppendLine(Convert.ToString(value, CultureInfo.InvariantCulture) is { Length: > 0 } text ? text : "-");

        Line("Rapor zamanı", time.GetUtcNow().ToString("u", CultureInfo.InvariantCulture));
        Line("Uygulama", view.AppVersion);
        Line(".NET", view.DotNetVersion);
        Line("WebView2", view.WebViewVersion);
        Line("Windows", view.OsVersion);
        Line("API", view.ApiHost);
        Line("API anahtarı", view.Credential switch { CredentialState.Stored => "Tanımlı", CredentialState.Missing => "Tanımsız", _ => "Okunamıyor" });
        Line("Ağ", view.NetworkAvailable ? "Var" : "Yok");
        Line("Son başarılı istek", view.LastSuccessAt?.ToString("u", CultureInfo.InvariantCulture));
        Line("Gecikme (ms)", view.LastLatencyMs);
        Line("Son hata", view.LastErrorCode);
        builder.AppendLine().AppendLine("Son istekler");
        foreach (var item in view.Requests)
        {
            builder.AppendLine(CultureInfo.InvariantCulture, $"{item.At:u} {item.Method} {item.Route} durum={item.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? "-"} süre={item.DurationMs}ms deneme={item.Attempts} kod={item.ErrorCode ?? "-"} id={item.CorrelationId}");
        }

        return builder.ToString();
    }
}
