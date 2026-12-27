using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using Microsoft.Win32;

namespace KargonomiDesktop.Shell;

internal sealed class DesktopShell(ISettingsStore settings) : IDesktopShell
{
    internal Func<string, string?>? SavePathOverride { get; set; }

    private MainWindow? _main;

    private MainWindow Main => _main ?? throw new AppException(ErrorCodes.BridgeFailed);

    public void Attach(MainWindow window) => _main = window;

    public Task<bool> PromptApiKeyAsync(Func<string, CancellationToken, Task> verifyAndStore, CancellationToken cancellationToken) => OnUi(() =>
    {
        using var dialog = new ApiKeyWindow(verifyAndStore, NativeTheme.IsDark(settings.Current.Theme), cancellationToken) { Owner = Main };
        using var registration = cancellationToken.Register(() => dialog.Dispatcher.BeginInvoke(dialog.Close));
        return dialog.ShowDialog() == true;
    });

    public Task<string?> PickSavePathAsync(string suggestedName, string filterLabel, string extension) => OnUi(() =>
    {
        if (SavePathOverride is { } pick)
            return pick(suggestedName);
        var dialog = new SaveFileDialog
        {
            FileName = suggestedName,
            Filter = $"{filterLabel} (*.{extension})|*.{extension}",
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog(Main) == true ? dialog.FileName : null;
    });

    public void OpenUrl(Uri url)
    {
        if (url.Scheme != Uri.UriSchemeHttps)
            throw new AppException(ErrorCodes.OperationBlocked);
        Start(url.AbsoluteUri, ErrorCodes.SystemResourceFailed);
    }

    public void OpenFolder(string path)
    {
        if (!Directory.Exists(path))
            throw new AppException(ErrorCodes.SystemResourceFailed);
        Start(path, ErrorCodes.SystemResourceFailed);
    }

    public void CopyText(string text)
    {
        try
        {
            Main.Dispatcher.Invoke(() => Clipboard.SetDataObject(text, copy: true));
        }
        catch (ExternalException error)
        {
            throw new AppException(ErrorCodes.SystemResourceFailed, error);
        }
    }

    public void ApplyTheme(ThemeMode theme) => Main.Dispatcher.BeginInvoke(() => Main.ApplyTheme(theme));

    public void LaunchInstallerAndExit(string path)
    {
        Start(path, ErrorCodes.UpdateInstallFailed, "/SILENT /NORESTART /RELAUNCH=1");
        Main.Dispatcher.BeginInvoke(() => Main.Close());
    }

    private static void Start(string target, string errorCode, string arguments = "")
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target, arguments) { UseShellExecute = true });
        }
        catch (Exception error) when (error is Win32Exception or FileNotFoundException)
        {
            throw new AppException(errorCode, error);
        }
    }

    private Task<T> OnUi<T>(Func<T> action) => Main.Dispatcher.InvokeAsync(action).Task;
}
