using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Abstractions;

public interface ICredentialVault
{
    CredentialState State { get; }

    string Read();
    void Store(string apiKey);
    void Clear();
}

public interface ISettingsStore
{
    AppSettings Current { get; }

    bool Recovered { get; }
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}

public interface IOperationJournal
{
    Task<IReadOnlyList<JournalEntry>> ListOpenAsync(CancellationToken cancellationToken);
    Task<JournalEntry?> FindAsync(string clientKey, CancellationToken cancellationToken);
    Task<JournalEntry?> FindOpenByFingerprintAsync(string fingerprint, CancellationToken cancellationToken);
    Task AddAsync(JournalEntry entry, CancellationToken cancellationToken);
    Task SetStateAsync(string clientKey, PendingState state, long? shipmentId, CancellationToken cancellationToken);
    Task RemoveAsync(string clientKey, CancellationToken cancellationToken);

    Task RecoverAsync(CancellationToken cancellationToken);
}

public sealed record JournalEntry(
    string ClientKey,
    string BuyerName,
    string Fingerprint,
    string MatchKey,
    PendingState State,
    DateTimeOffset StartedAt,
    long? ShipmentId);

public interface IDraftStore
{
    Task<DraftView?> GetAsync(CancellationToken cancellationToken);
    Task SaveAsync(DraftInput draft, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
}

public interface ILocationCache
{
    Task<CachedLocations?> GetAsync(string key, CancellationToken cancellationToken);
    Task SetAsync(string key, IReadOnlyList<Location> items, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
}

public sealed record CachedLocations(IReadOnlyList<Location> Items, DateTimeOffset StoredAt);

public interface IPdfRenderer
{
    Task<IReadOnlyList<byte[]>> RenderAsync(byte[] pdf, int dpi, CancellationToken cancellationToken);
}

public interface IPrintService
{
    IReadOnlyList<PrinterView> List();

    Task PrintAsync(byte[] pdf, string printer, int copies, string documentName, CancellationToken cancellationToken);
}

public interface IDesktopShell
{
    Task<bool> PromptApiKeyAsync(Func<string, CancellationToken, Task> verifyAndStore, CancellationToken cancellationToken);
    Task<string?> PickSavePathAsync(string suggestedName, string filterLabel, string extension);
    void OpenUrl(Uri url);
    void OpenFolder(string path);
    void CopyText(string text);
    void ApplyTheme(ThemeMode theme);
    void LaunchInstallerAndExit(string path);
}

public interface IFileWriter
{
    Task WriteAsync(string path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);
}

public interface IRequestMonitor
{
    IReadOnlyList<RequestTrace> Recent { get; }
    DateTimeOffset? LastSuccessAt { get; }
    int? LastLatencyMs { get; }
    string? LastErrorCode { get; }
    DateTimeOffset? LastErrorAt { get; }
    void Record(RequestTrace trace);
}

public interface INetworkStatus
{
    bool IsAvailable { get; }
}

public interface ILogStore
{
    string Directory { get; }
    long SizeBytes { get; }
    void Clear();
}

public interface IRuntimeInfo
{
    string AppVersion { get; }
    string DotNetVersion { get; }
    string WebViewVersion { get; }
    string OsVersion { get; }
    string ApiHost { get; }
}

public interface IUpdateService
{
    Task<UpdateView> CheckAsync(CancellationToken cancellationToken);
    Task<UpdateView> DownloadAsync(IProgress<int> progress, CancellationToken cancellationToken);

    Task<string> GetVerifiedInstallerAsync(CancellationToken cancellationToken);
}

public interface IEventPublisher
{
    void Publish(BridgeEvent bridgeEvent);
}
