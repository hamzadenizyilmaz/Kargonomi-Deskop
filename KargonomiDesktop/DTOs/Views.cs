using KargonomiDesktop.Models;

namespace KargonomiDesktop.DTOs;

public enum ThemeMode
{
    System,
    Light,
    Dark,
}

public sealed record AppSettings
{
    public ThemeMode Theme { get; init; } = ThemeMode.Light;
    public int TimeoutSeconds { get; init; } = 30;
    public long? DefaultWarehouseId { get; init; }
    public string? DefaultPrinter { get; init; }
    public int PrintCopies { get; init; } = 1;
    public BarcodeOptions Barcode { get; init; } = new();
    public bool CheckUpdatesOnStart { get; init; } = true;
    public int LogRetentionDays { get; init; } = 14;
}

public enum CredentialState
{
    Missing,
    Stored,

    Unreadable,
}

public sealed record BootstrapView(
    string Version,
    CredentialState Credential,
    AppSettings Settings,
    bool SettingsRecovered,
    IReadOnlyList<StatusInfo> Statuses,
    IReadOnlyList<string> WebhookEvents);

public sealed record ConnectionView(bool Connected, string? ErrorCode, string? Message, int? LatencyMs, DateTimeOffset CheckedAt);

public sealed record CredentialView(CredentialState State, bool Changed);

public sealed record ShipmentListView
{
    public required IReadOnlyList<Shipment> Items { get; init; }
    public required QueryScope Scope { get; init; }
    public required int Page { get; init; }
    public required int LastPage { get; init; }

    public required int Matched { get; init; }

    public required int Total { get; init; }
    public required DateTimeOffset AsOf { get; init; }
    public required IReadOnlyList<string> Carriers { get; init; }
}

public sealed record ScanView(int Loaded, int Total, bool Complete, DateTimeOffset AsOf);

public sealed record ScanProgress(int Page, int LastPage, int Loaded);

public sealed record StatusCount(string Status, string Label, StatusGroup Group, int Count);

public sealed record DashboardView
{
    public required int Total { get; init; }
    public required IReadOnlyList<Shipment> Recent { get; init; }

    public required int Counted { get; init; }

    public required bool Complete { get; init; }
    public required IReadOnlyList<StatusCount> Distribution { get; init; }
    public required DateTimeOffset AsOf { get; init; }
    public DateTimeOffset? DistributionAsOf { get; init; }
}

public sealed record ShipmentPreview(ShipmentInput Shipment, int PackageCount, decimal TotalDesi, string? SenderPlace, string BuyerPlace);

public sealed record PriceView(Shipment Shipment, IReadOnlyList<PriceOffer> Offers, bool MixedVat, DateTimeOffset AsOf);

public sealed record BarcodeView(string DocumentId, long ShipmentId, int PageCount, IReadOnlyList<string> PageUrls, long SizeBytes);

public sealed record SaveView(bool Saved, string? FileName);

public sealed record PrintItem(long ShipmentId, bool Accepted, string? ErrorCode, string? Message);

public sealed record PrintView(IReadOnlyList<PrintItem> Items, string Printer);

public sealed record PrinterView(string Name, bool IsDefault);

public sealed record WarehouseListView(IReadOnlyList<KargonomiDesktop.Models.Warehouse> Items, bool Derived);

public sealed record LocationListView(IReadOnlyList<Location> Items, bool FromCache, DateTimeOffset AsOf);

public sealed record CreditView(decimal Amount, DateTimeOffset AsOf);

public enum PendingState
{
    InFlight,
    Uncertain,
    Completed,
}

public sealed record PendingView(string ClientKey, string BuyerName, PendingState State, DateTimeOffset StartedAt, long? ShipmentId);

public sealed record ReconcileView(bool Found, long? ShipmentId);

public sealed record DraftView(string ClientKey, ShipmentInput Shipment, DateTimeOffset SavedAt);

public enum UpdatePhase
{
    UpToDate,
    Available,
    Ready,
}

public sealed record UpdateView
{
    public required UpdatePhase Phase { get; init; }
    public string? NextVersion { get; init; }
    public string? Notes { get; init; }
    public string? ReleaseUrl { get; init; }

    public required bool CanInstall { get; init; }
}

public sealed record DiagnosticsView
{
    public required string AppVersion { get; init; }
    public required string DotNetVersion { get; init; }
    public required string WebViewVersion { get; init; }
    public required string OsVersion { get; init; }
    public required string ApiHost { get; init; }
    public required CredentialState Credential { get; init; }
    public DateTimeOffset? LastSuccessAt { get; init; }
    public int? LastLatencyMs { get; init; }
    public string? LastErrorCode { get; init; }
    public DateTimeOffset? LastErrorAt { get; init; }
    public required bool NetworkAvailable { get; init; }
    public required long LogSizeBytes { get; init; }
    public required IReadOnlyList<RequestTrace> Requests { get; init; }
}

public sealed record RequestTrace(
    DateTimeOffset At,
    string Operation,
    string Method,
    string Route,
    int? HttpStatus,
    int DurationMs,
    int Attempts,
    string? ErrorCode,
    string CorrelationId);
