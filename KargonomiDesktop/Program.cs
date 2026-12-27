using System.Windows;
using KargonomiDesktop.Hosting;
using KargonomiDesktop.Shell;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Storage;
using KargonomiDesktop.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop;

internal static partial class Program
{
    private const string InstanceName = "Kargonomi.Desktop";

    [STAThread]
    public static int Main()
    {
        // WebView2 dışarıdan verilen ayarları kullanmasın.
        foreach (var name in (string[])["WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS", "WEBVIEW2_BROWSER_EXECUTABLE_FOLDER", "WEBVIEW2_USER_DATA_FOLDER", "WEBVIEW2_CHANNEL_SEARCH_KIND", "WEBVIEW2_RELEASE_CHANNEL_PREFERENCE", "WEBVIEW2_RELEASE_CHANNELS"])
            Environment.SetEnvironmentVariable(name, null);

        using var instance = new Mutex(initiallyOwned: true, InstanceName, out var isFirst);
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Activate");
        if (!isFirst)
        {
            activate.Set();
            return 0;
        }

        ServiceProvider services;
        try
        {
            services = Composition.Build(new AppPaths());
        }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
        {
            ShowFatal(ErrorCodes.SystemResourceFailed);
            return 1;
        }

        using (services)
            return Run(services, activate);
    }

    private static int Run(ServiceProvider services, EventWaitHandle activate)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(InstanceName);
        var application = new System.Windows.Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        application.DispatcherUnhandledException += (_, e) =>
        {
            LogUnhandled(logger, ErrorCodes.Unexpected, e.Exception);
            ShowFatal(ErrorCodes.Unexpected);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogFatal(logger, ErrorCodes.Unexpected, e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogUnhandled(logger, ErrorCodes.Unexpected, e.Exception);
            e.SetObserved();
        };

        MainWindow window;
        try
        {
            Task.Run(() => services.GetRequiredService<LocalStore>().InitializeAsync(CancellationToken.None)).GetAwaiter().GetResult();
            services.GetRequiredService<LogStore>().Prune(services.GetRequiredService<SettingsStore>().Current.LogRetentionDays);
            window = services.GetRequiredService<MainWindow>();
        }
        catch (AppException error)
        {
            LogFatal(logger, error.Code, error);
            ShowFatal(error.Code);
            return 1;
        }
        catch (Exception error)
        {
            LogFatal(logger, ErrorCodes.StartupFailed, error);
            ShowFatal(ErrorCodes.StartupFailed);
            return 1;
        }

        var registration = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) => window.Dispatcher.BeginInvoke(() =>
        {
            if (window.WindowState == WindowState.Minimized)
                window.WindowState = WindowState.Normal;
            window.Activate();
        }), null, Timeout.Infinite, executeOnlyOnce: false);
        LogStarted(logger);
        try
        {
            return application.Run(window);
        }
        finally
        {
            registration.Unregister(null);
            LogStopped(logger);
        }
    }

    private static void ShowFatal(string code)
    {
        var definition = ErrorCatalog.Get(code);
        MessageBox.Show($"{definition.UserMessage}\n{definition.UserAction}\n\n{code}", "Kargonomi Desktop", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    [LoggerMessage(LogLevel.Information, "Uygulama başlatıldı.")]
    private static partial void LogStarted(ILogger logger);

    [LoggerMessage(LogLevel.Information, "Uygulama kapatıldı.")]
    private static partial void LogStopped(ILogger logger);

    [LoggerMessage(LogLevel.Error, "Beklenmeyen hata. Kod: {Code}")]
    private static partial void LogUnhandled(ILogger logger, string code, Exception error);

    [LoggerMessage(LogLevel.Critical, "Uygulama durduruldu. Kod: {Code}")]
    private static partial void LogFatal(ILogger logger, string code, Exception? error);
}
