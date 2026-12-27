using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Bridge;
using KargonomiDesktop.Services;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Hosting;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace KargonomiDesktop.Shell;

internal sealed partial class MainWindow : Window
{
    private const int MaximumCrashes = 3;
    private static readonly TimeSpan CrashWindow = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(60);

    private readonly BridgeRouter _router;
    private readonly EventPublisher _events;
    private readonly BarcodeService _barcodes;
    private readonly KeyedGate _writes;
    private readonly ISettingsStore _settings;
    private readonly AppPaths _paths;
    private readonly ILogger<MainWindow> _logger;
    private readonly Queue<DateTimeOffset> _crashes = new();

    private WebView2? _view;
    private bool _closing;

    public MainWindow(
        BridgeRouter router,
        EventPublisher events,
        BarcodeService barcodes,
        KeyedGate writes,
        ISettingsStore settings,
        AppPaths paths,
        DesktopShell shell,
        ILogger<MainWindow> logger)
    {
        _router = router;
        _events = events;
        _barcodes = barcodes;
        _writes = writes;
        _settings = settings;
        _paths = paths;
        _logger = logger;
        InitializeComponent();
        shell.Attach(this);
        var area = SystemParameters.WorkArea;
        (Width, Height) = (Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        (MinWidth, MinHeight) = (Math.Min(MinWidth, area.Width), Math.Min(MinHeight, area.Height));
        ApplyTheme(settings.Current.Theme);

        Loaded += OnLoaded;
        Closing += OnClosing;
        Closed += OnClosed;
        _events.Published += Post;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
    }

    internal WebView2? View => _view;

    public void ApplyTheme(ThemeMode theme)
    {
        var dark = NativeTheme.IsDark(theme);
        NativeTheme.Apply(this, dark);
        if (_view is not { } view)
            return;
        view.DefaultBackgroundColor = Background(dark);
        if (view.CoreWebView2 is { } core)
            _ = core.ExecuteScriptAsync(WebViewPolicy.ThemeScript(dark));
    }

    private static new System.Drawing.Color Background(bool dark) =>
        dark ? System.Drawing.Color.FromArgb(0x0F, 0x17, 0x2A) : System.Drawing.Color.White;

    private async void OnLoaded(object sender, RoutedEventArgs e) => await StartViewAsync();

    private async void OnRetry(object sender, RoutedEventArgs e)
    {
        _crashes.Clear();
        await StartViewAsync();
    }

    private async Task StartViewAsync()
    {
        FailurePanel.Visibility = Visibility.Collapsed;
        RemoveView();
        var view = new WebView2 { DefaultBackgroundColor = Background(NativeTheme.IsDark(_settings.Current.Theme)), AllowExternalDrop = false };
        _view = view;
        ViewHost.Children.Add(view);
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(null, _paths.WebView, new CoreWebView2EnvironmentOptions
            {
                AreBrowserExtensionsEnabled = false,
                AllowSingleSignOnUsingOSPrimaryAccount = false,
                IsCustomCrashReportingEnabled = true,
                Language = "tr-TR",
            });
            var options = environment.CreateCoreWebView2ControllerOptions();
            options.IsInPrivateModeEnabled = true;
            await view.EnsureCoreWebView2Async(environment, options);
            Configure(view.CoreWebView2, environment);
            ApplyTheme(_settings.Current.Theme);
            view.CoreWebView2.Navigate(WebViewPolicy.StartPage);
            view.Focus();
        }
        catch (WebView2RuntimeNotFoundException error)
        {
            Fail(ErrorCodes.ComponentMissing, error);
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or ArgumentException or UnauthorizedAccessException)
        {
            Fail(ErrorCodes.UiFailed, error);
        }
    }

    private void Configure(CoreWebView2 core, CoreWebView2Environment environment)
    {
        var settings = core.Settings;
        settings.AreDevToolsEnabled = false;
        settings.AreDefaultContextMenusEnabled = false;
        settings.AreHostObjectsAllowed = false;
        settings.AreDefaultScriptDialogsEnabled = false;
        settings.AreBrowserAcceleratorKeysEnabled = false;
        settings.IsBuiltInErrorPageEnabled = false;
        settings.IsGeneralAutofillEnabled = false;
        settings.IsPasswordAutosaveEnabled = false;
        settings.IsStatusBarEnabled = false;
        settings.IsSwipeNavigationEnabled = false;
        settings.IsPinchZoomEnabled = false;
        settings.IsZoomControlEnabled = true;

        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
        core.WebResourceRequested += (_, e) =>
        {
            var found = WebViewPolicy.Resolve(e.Request.Uri, e.Request.Method, NativeTheme.IsDark(_settings.Current.Theme), _barcodes.GetPage);
            e.Response = found is { } asset
                ? environment.CreateWebResourceResponse(asset.Content, 200, "OK", WebViewPolicy.Headers(asset.ContentType))
                : environment.CreateWebResourceResponse(null, 403, "Forbidden", string.Empty);
        };
        core.NavigationStarting += (_, e) =>
        {
            if (WebViewPolicy.IsTrustedSource(e.Uri))
                return;
            e.Cancel = true;
            LogBlocked(ErrorCodes.OperationBlocked, "navigation");
        };
        core.FrameNavigationStarting += (_, e) => e.Cancel = true;
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.DownloadStarting += (_, e) => e.Cancel = true;
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
        core.LaunchingExternalUriScheme += (_, e) => e.Cancel = true;
        core.ServerCertificateErrorDetected += (_, e) => e.Action = CoreWebView2ServerCertificateErrorAction.Cancel;
        core.WebMessageReceived += OnMessage;
        core.ProcessFailed += OnProcessFailed;
    }

    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!WebViewPolicy.IsTrustedSource(e.Source))
        {
            LogBlocked(ErrorCodes.SecurityCheckFailed, "message");
            return;
        }

        string message;
        try
        {
            message = e.TryGetWebMessageAsString();
        }
        catch (ArgumentException)
        {
            LogBlocked(ErrorCodes.BridgeInvalidRequest, "message");
            return;
        }

        var response = await Task.Run(() => _router.HandleAsync(message));
        if (response is not null)
            Post(response);
    }

    private void Post(string json) => Dispatcher.BeginInvoke(() =>
    {
        try
        {
            if (_view?.CoreWebView2 is { } core && WebViewPolicy.IsTrustedSource(core.Source))
                core.PostWebMessageAsJson(json);
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or ObjectDisposedException)
        {
            // Arayüz yeniden yükleniyor.
            LogPostFailed(ErrorCodes.BridgeFailed, error);
        }
    });

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        LogProcessFailed(ErrorCodes.ViewCrashed, e.ProcessFailedKind.ToString(), e.Reason.ToString());
        if (e.ProcessFailedKind is not (CoreWebView2ProcessFailedKind.BrowserProcessExited or CoreWebView2ProcessFailedKind.RenderProcessExited or CoreWebView2ProcessFailedKind.RenderProcessUnresponsive))
            return; // WebView2 kendisi yeniden başlatır.

        var now = DateTimeOffset.UtcNow;
        while (_crashes.TryPeek(out var oldest) && now - oldest > CrashWindow)
            _crashes.Dequeue();
        _crashes.Enqueue(now);
        if (_crashes.Count > MaximumCrashes)
            Fail(ErrorCodes.ViewCrashed, null);
        else
            Dispatcher.BeginInvoke(async () => await StartViewAsync());
    }

    private void Fail(string code, Exception? error)
    {
        LogFailure(code, error);
        RemoveView();
        var definition = ErrorCatalog.Get(code);
        FailureMessage.Text = definition.UserMessage;
        FailureAction.Text = definition.UserAction;
        FailureCode.Text = code;
        FailurePanel.Visibility = Visibility.Visible;
    }

    private void RemoveView()
    {
        if (_view is not { } view)
            return;
        _view = null;
        ViewHost.Children.Clear();
        view.Dispose();
    }

    private void OnNetworkChanged(object? sender, NetworkAvailabilityEventArgs e) =>
        _events.Publish(new BridgeEvent(BridgeEvents.NetworkChanged, e.IsAvailable));

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General && _settings.Current.Theme == DTOs.ThemeMode.System)
            Dispatcher.BeginInvoke(() => ApplyTheme(DTOs.ThemeMode.System));
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_writes.IsIdle)
            return;
        e.Cancel = true;
        if (_closing)
            return;
        _closing = true;
        Title = "Kargonomi Desktop - İşlem tamamlanıyor...";
        ViewHost.IsEnabled = false;
        var deadline = DateTimeOffset.UtcNow + CloseWait;
        while (!_writes.IsIdle && DateTimeOffset.UtcNow < deadline)
            await Task.Delay(100);
        Closing -= OnClosing;
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _events.Published -= Post;
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        _router.CancelAll();
        _barcodes.Clear();
        RemoveView();
    }

    [LoggerMessage(LogLevel.Error, "Arayüz isteği engellendi. Kod: {Code} Tür: {Kind}")]
    private partial void LogBlocked(string code, string kind);

    [LoggerMessage(LogLevel.Warning, "Arayüze yanıt iletilemedi. Kod: {Code}")]
    private partial void LogPostFailed(string code, Exception error);

    [LoggerMessage(LogLevel.Error, "WebView2 süreci durdu. Kod: {Code} Tür: {Kind} Neden: {Reason}")]
    private partial void LogProcessFailed(string code, string kind, string reason);

    [LoggerMessage(LogLevel.Error, "Arayüz başlatılamadı. Kod: {Code}")]
    private partial void LogFailure(string code, Exception? error);
}
