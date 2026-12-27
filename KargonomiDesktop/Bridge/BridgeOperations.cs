using System.Text.RegularExpressions;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Services;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Bridge;

public sealed partial class BridgeOperations(
    ShipmentService shipments,
    PricingService pricing,
    BarcodeService barcodes,
    WarehouseService warehouses,
    LocationService locations,
    WebhookService webhooks,
    AccountService account,
    ExportService exports,
    DiagnosticsService diagnostics,
    IUpdateService updates,
    ICredentialVault vault,
    ISettingsStore settings,
    IDraftStore drafts,
    ILocationCache cache,
    IPrintService printing,
    ILogStore logs,
    IDesktopShell shell,
    IRuntimeInfo runtime,
    IEventPublisher events,
    ILogger<BridgeOperations> logger)
{
    private static readonly TimeSpan Api = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Local = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan Interactive = TimeSpan.FromMinutes(30);

    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "app.kargonomi.com.tr", "www.kargonomi.com.tr", "github.com",
    };

    public void Register(BridgeRouter router)
    {
        RegisterApplication(router);
        RegisterShipments(router);
        RegisterDocuments(router);
        RegisterResources(router);
    }

    private void RegisterApplication(BridgeRouter router)
    {
        router.Register("app.bootstrap", ErrorCodes.StartupFailed, Local, _ => Value(new BootstrapView(
            runtime.AppVersion, vault.State, settings.Current, settings.Recovered, ShipmentStatus.All, WebhookRules.EventTypes)));
        router.Register<UrlRequest>("app.openUrl", ErrorCodes.SystemResourceFailed, Local, (request, _) =>
        {
            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps
                || url.UserInfo.Length > 0 || !url.IsDefaultPort || !AllowedHosts.Contains(url.IdnHost))
            {
                throw new AppException(ErrorCodes.OperationBlocked);
            }

            shell.OpenUrl(url);
            return Done;
        });
        router.Register<TextRequest>("app.copy", ErrorCodes.SystemResourceFailed, Local, (request, _) =>
        {
            if (request.Text.Length is 0 or > 4096)
                throw new AppException(ErrorCodes.BridgeInvalidRequest);
            shell.CopyText(request.Text);
            return Done;
        });
        router.Register<FrontendErrorRequest>("app.reportError", ErrorCodes.UiFailed, Local, (request, _) =>
        {
            // Hata metninde müşteri bilgisi olabilir, günlüğe yazılmaz.
            if (!ErrorCatalog.Contains(request.Code) || !SafeNameRegex().IsMatch(request.Name))
                throw new AppException(ErrorCodes.BridgeInvalidRequest);
            LogFrontendError(request.Code, request.Name, request.Location is { } location && SafePathRegex().IsMatch(location) ? location : "-");
            return Done;
        });
        router.Register("credentials.prompt", ErrorCodes.ApiKeyStoreFailed, Interactive, async token => await account.PromptKeyAsync(token).ConfigureAwait(false));
        router.Register("credentials.remove", ErrorCodes.ApiKeyStoreFailed, Local, async token => await account.RemoveKeyAsync(token).ConfigureAwait(false));
        router.Register("connection.test", ErrorCodes.ConnectionFailed, Api, async token => await account.TestAsync(token).ConfigureAwait(false));
        router.Register("account.credit", ErrorCodes.CreditFailed, Api, async token => await account.CreditAsync(token).ConfigureAwait(false));
        router.Register<AppSettings>("settings.save", ErrorCodes.ConfigSaveFailed, Local, async (request, token) => await account.SaveSettingsAsync(request, token).ConfigureAwait(false));
        router.Register("diagnostics.get", ErrorCodes.SystemResourceFailed, Local, _ => Value(diagnostics.Get()));
        router.Register("diagnostics.copy", ErrorCodes.SystemResourceFailed, Local, _ =>
        {
            diagnostics.CopyReport();
            return Done;
        });
        router.Register("diagnostics.save", ErrorCodes.FileSaveFailed, Interactive, async token => await diagnostics.SaveReportAsync(token).ConfigureAwait(false));
        router.Register("logs.open", ErrorCodes.SystemResourceFailed, Local, _ =>
        {
            shell.OpenFolder(logs.Directory);
            return Done;
        });
        router.Register("logs.clear", ErrorCodes.FileReadFailed, Local, _ =>
        {
            logs.Clear();
            return Done;
        });
        router.Register("updates.check", ErrorCodes.UpdateCheckFailed, Api, async token => await updates.CheckAsync(token).ConfigureAwait(false));
        router.Register("updates.download", ErrorCodes.UpdateDownloadFailed, Interactive, async token =>
            await updates.DownloadAsync(new EventProgress(events), token).ConfigureAwait(false));
        router.Register("updates.install", ErrorCodes.UpdateInstallFailed, Local, async token =>
        {
            shell.LaunchInstallerAndExit(await updates.GetVerifiedInstallerAsync(token).ConfigureAwait(false));
            return null;
        });
    }

    private void RegisterShipments(BridgeRouter router)
    {
        router.Register("dashboard.get", ErrorCodes.ShipmentsLoadFailed, Api, async token => await shipments.DashboardAsync(token).ConfigureAwait(false));
        router.Register<ShipmentQuery>("shipments.query", ErrorCodes.ShipmentsLoadFailed, Interactive, async (request, token) => await shipments.QueryAsync(request, token).ConfigureAwait(false));
        router.Register("shipments.scan", ErrorCodes.ShipmentsLoadFailed, Interactive, async token => await shipments.ScanAsync(token).ConfigureAwait(false));
        router.Register<IdRequest>("shipments.get", ErrorCodes.ShipmentNotFound, Api, async (request, token) => await shipments.GetAsync(Id(request.Id), token).ConfigureAwait(false));
        router.Register<ShipmentInput>("shipments.preview", ErrorCodes.ShipmentCreateFailed, Api, async (request, token) => await shipments.PreviewAsync(request, token).ConfigureAwait(false));
        router.Register<CreateShipmentRequest>("shipments.create", ErrorCodes.ShipmentCreateFailed, Api, async (request, token) => await shipments.CreateAsync(request, token).ConfigureAwait(false));
        router.Register<UpdateShipmentRequest>("shipments.update", ErrorCodes.ShipmentUpdateFailed, Api, async (request, token) => await shipments.UpdateAsync(Id(request.Id), request.Shipment, token).ConfigureAwait(false));
        router.Register<IdRequest>("shipments.delete", ErrorCodes.ShipmentDeleteFailed, Api, async (request, token) =>
        {
            await shipments.DeleteAsync(Id(request.Id), token).ConfigureAwait(false);
            return null;
        });
        router.Register<IdRequest>("shipments.cancel", ErrorCodes.ShipmentCancelFailed, Api, async (request, token) => await shipments.CancelAsync(Id(request.Id), token).ConfigureAwait(false));
        router.Register<ExportRequest>("shipments.export", ErrorCodes.ExportFailed, Interactive, async (request, token) => await exports.ExportAsync(request, token).ConfigureAwait(false));
        router.Register("pending.list", ErrorCodes.DatabaseUnavailable, Local, async token => await shipments.PendingAsync(token).ConfigureAwait(false));
        router.Register<PendingRequest>("pending.reconcile", ErrorCodes.ApiOutcomeUnknown, Api, async (request, token) => await shipments.ReconcileAsync(request.ClientKey, token).ConfigureAwait(false));
        router.Register<PendingRequest>("pending.dismiss", ErrorCodes.DatabaseWriteFailed, Local, async (request, token) =>
        {
            await shipments.DismissPendingAsync(request.ClientKey, token).ConfigureAwait(false);
            return null;
        });
        router.Register("draft.get", ErrorCodes.DatabaseUnavailable, Local, async token =>
        {
            var draft = await drafts.GetAsync(token).ConfigureAwait(false);
            if (draft is null || !await shipments.IsCompletedAsync(draft.ClientKey, token).ConfigureAwait(false))
                return draft;
            await drafts.ClearAsync(token).ConfigureAwait(false);
            return null;
        });
        router.Register<DraftInput>("draft.save", ErrorCodes.DatabaseWriteFailed, Local, async (request, token) =>
        {
            await drafts.SaveAsync(request, token).ConfigureAwait(false);
            return null;
        });
        router.Register("draft.clear", ErrorCodes.DatabaseWriteFailed, Local, async token =>
        {
            await drafts.ClearAsync(token).ConfigureAwait(false);
            return null;
        });
        router.Register<IdRequest>("pricing.compare", ErrorCodes.PricesFailed, Api, async (request, token) => await pricing.CompareAsync(Id(request.Id), token).ConfigureAwait(false));
        router.Register<ConfirmPriceRequest>("pricing.confirm", ErrorCodes.CarrierSelectFailed, Api, async (request, token) =>
        {
            Id(request.ShipmentId);
            return await pricing.ConfirmAsync(request, token).ConfigureAwait(false);
        });
    }

    private void RegisterDocuments(BridgeRouter router)
    {
        router.Register<BarcodeRequest>("barcode.load", ErrorCodes.BarcodeFailed, Api, async (request, token) =>
            await barcodes.LoadAsync(Id(request.ShipmentId), request.Options ?? settings.Current.Barcode, token).ConfigureAwait(false));
        router.Register<DocumentRequest>("barcode.save", ErrorCodes.FileSaveFailed, Interactive, async (request, token) => await barcodes.SaveAsync(request.DocumentId, token).ConfigureAwait(false));
        router.Register<PrintRequest>("barcode.print", ErrorCodes.PrintStartFailed, Interactive, async (request, token) =>
        {
            foreach (var id in request.ShipmentIds)
                Id(id);
            return await barcodes.PrintAsync(request, settings.Current, token).ConfigureAwait(false);
        });
        router.Register("printers.list", ErrorCodes.PrinterAccessFailed, Local, async token => await Task.Run(printing.List, token).ConfigureAwait(false));
    }

    private void RegisterResources(BridgeRouter router)
    {
        router.Register("warehouses.list", ErrorCodes.WarehousesFailed, Api, async token => await warehouses.ListAsync(token).ConfigureAwait(false));
        router.Register<WarehouseInput>("warehouses.create", ErrorCodes.WarehouseCreateFailed, Api, async (request, token) =>
        {
            await warehouses.CreateAsync(request, token).ConfigureAwait(false);
            return null;
        });
        router.Register<StatesRequest>("locations.states", ErrorCodes.StatesFailed, Api, async (request, token) => await locations.StatesAsync(request.Refresh, token).ConfigureAwait(false));
        router.Register<CitiesRequest>("locations.cities", ErrorCodes.CitiesFailed, Api, async (request, token) => await locations.CitiesAsync(Id(request.StateId), request.Refresh, token).ConfigureAwait(false));
        router.Register("locations.clearCache", ErrorCodes.CacheFailed, Local, async token =>
        {
            await cache.ClearAsync(token).ConfigureAwait(false);
            return null;
        });
        router.Register("webhooks.list", ErrorCodes.WebhooksFailed, Api, async token => await webhooks.ListAsync(token).ConfigureAwait(false));
        router.Register<IdRequest>("webhooks.get", ErrorCodes.WebhooksFailed, Api, async (request, token) => await webhooks.GetAsync(Id(request.Id), token).ConfigureAwait(false));
        router.Register<WebhookInput>("webhooks.create", ErrorCodes.WebhookCreateFailed, Api, async (request, token) =>
        {
            await webhooks.CreateAsync(request, token).ConfigureAwait(false);
            return null;
        });
        router.Register<UpdateWebhookRequest>("webhooks.update", ErrorCodes.WebhookUpdateFailed, Api, async (request, token) =>
        {
            await webhooks.UpdateAsync(Id(request.Id), request.Webhook, token).ConfigureAwait(false);
            return null;
        });
        router.Register<IdRequest>("webhooks.delete", ErrorCodes.WebhookDeleteFailed, Api, async (request, token) =>
        {
            await webhooks.DeleteAsync(Id(request.Id), token).ConfigureAwait(false);
            return null;
        });
    }

    private static Task<object?> Done => Task.FromResult<object?>(null);

    private static Task<object?> Value(object value) => Task.FromResult<object?>(value);

    private static long Id(long id) => id > 0 ? id : throw new AppException(ErrorCodes.BridgeInvalidRequest);

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9]{0,63}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex SafeNameRegex();

    [GeneratedRegex("^/[a-z/-]{0,64}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex SafePathRegex();

    [LoggerMessage(LogLevel.Error, "Arayüz hatası. Kod: {ErrorCode} Tür: {ErrorName} Ekran: {Location}")]
    private partial void LogFrontendError(string errorCode, string errorName, string location);

    private sealed class EventProgress(IEventPublisher events) : IProgress<int>
    {
        public void Report(int value) => events.Publish(new BridgeEvent(BridgeEvents.UpdateProgress, value));
    }
}
