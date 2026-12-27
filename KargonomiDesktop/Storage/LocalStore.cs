using System.Security.Cryptography;
using System.Text.Json;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;
using KargonomiDesktop.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Storage;

public sealed partial class LocalStore(AppPaths paths, TimeProvider time, ILogger<LocalStore> logger)
    : IOperationJournal, IDraftStore, ILocationCache
{
    public static readonly TimeSpan CompletedRetention = TimeSpan.FromDays(7);
    public static readonly TimeSpan DraftRetention = TimeSpan.FromDays(7);
    private const int DraftId = 1;

    private readonly DbContextOptions<LocalDbContext> _options = new DbContextOptionsBuilder<LocalDbContext>()
        .UseSqlite(new SqliteConnectionStringBuilder { DataSource = paths.DatabaseFile, DefaultTimeout = 10, Pooling = false }.ToString())
        .Options;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (File.Exists(paths.DatabaseFile) && !await IsHealthyAsync(cancellationToken).ConfigureAwait(false))
        {
            var quarantine = $"{paths.DatabaseFile}.corrupt-{time.GetUtcNow():yyyyMMddHHmmss}";
            try
            {
                foreach (var suffix in (string[])["", "-wal", "-shm"])
                {
                    if (File.Exists(paths.DatabaseFile + suffix))
                        File.Move(paths.DatabaseFile + suffix, quarantine + suffix);
                }
            }
            catch (Exception error) when (AtomicFile.IsIoFailure(error))
            {
                throw new AppException(ErrorCodes.DatabaseUnavailable, error);
            }

            LogCorrupted(ErrorCodes.DatabaseCorrupted);
        }

        try
        {
            await using var context = new LocalDbContext(_options);
            var known = context.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            var applied = (await context.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToArray();
            if (applied.Any(name => !known.Contains(name)))
                throw new AppException(ErrorCodes.DatabaseMigrationFailed);
            if (applied.Length < known.Count)
            {
                if (applied.Length > 0)
                    File.Copy(paths.DatabaseFile, $"{paths.DatabaseFile}.backup", overwrite: true);
                await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is SqliteException or DbUpdateException || AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.DatabaseMigrationFailed, error);
        }

        await RecoverAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<JournalEntry>> ListOpenAsync(CancellationToken cancellationToken) => ReadAsync<IReadOnlyList<JournalEntry>>(
        async context => [.. (await context.Journal.AsNoTracking().Where(row => row.State != PendingState.Completed).OrderBy(row => row.StartedAtMs).ToListAsync(cancellationToken).ConfigureAwait(false)).Select(ToEntry)]);

    public Task<JournalEntry?> FindAsync(string clientKey, CancellationToken cancellationToken) => ReadAsync(
        async context => await context.Journal.AsNoTracking().FirstOrDefaultAsync(row => row.ClientKey == clientKey, cancellationToken).ConfigureAwait(false) is { } row ? ToEntry(row) : null);

    public Task<JournalEntry?> FindOpenByFingerprintAsync(string fingerprint, CancellationToken cancellationToken) => ReadAsync(
        async context => await context.Journal.AsNoTracking().FirstOrDefaultAsync(row => row.Fingerprint == fingerprint && row.State != PendingState.Completed, cancellationToken).ConfigureAwait(false) is { } row ? ToEntry(row) : null);

    public Task AddAsync(JournalEntry entry, CancellationToken cancellationToken) => WriteAsync(async context =>
    {
        context.Journal.Add(new JournalRow
        {
            ClientKey = entry.ClientKey,
            ProtectedBuyerName = DataProtector.Protect(entry.BuyerName),
            Fingerprint = entry.Fingerprint,
            MatchKey = entry.MatchKey,
            State = entry.State,
            StartedAtMs = entry.StartedAt.ToUnixTimeMilliseconds(),
            ShipmentId = entry.ShipmentId,
        });
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    });

    public Task SetStateAsync(string clientKey, PendingState state, long? shipmentId, CancellationToken cancellationToken) => WriteAsync(async context =>
    {
        if (await context.Journal.FindAsync([clientKey], cancellationToken).ConfigureAwait(false) is not { } row)
            return;
        row.State = state;
        row.ShipmentId = shipmentId;
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    });

    public Task RemoveAsync(string clientKey, CancellationToken cancellationToken) => WriteAsync(
        context => context.Journal.Where(row => row.ClientKey == clientKey).ExecuteDeleteAsync(cancellationToken));

    public Task RecoverAsync(CancellationToken cancellationToken) => WriteAsync(async context =>
    {
        var oldest = (time.GetUtcNow() - CompletedRetention).ToUnixTimeMilliseconds();
        await context.Journal.Where(row => row.State == PendingState.InFlight)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.State, PendingState.Uncertain), cancellationToken).ConfigureAwait(false);
        await context.Journal.Where(row => row.State == PendingState.Completed && row.StartedAtMs < oldest).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
    });

    async Task<DraftView?> IDraftStore.GetAsync(CancellationToken cancellationToken)
    {
        var row = await ReadAsync(context => context.Drafts.AsNoTracking().FirstOrDefaultAsync(cancellationToken)).ConfigureAwait(false);
        if (row is null)
            return null;
        var savedAt = DateTimeOffset.FromUnixTimeMilliseconds(row.SavedAtMs);
        if (time.GetUtcNow() - savedAt <= DraftRetention)
        {
            try
            {
                if (JsonSerializer.Deserialize<DraftInput>(DataProtector.Unprotect(row.ProtectedContent)) is { } draft)
                    return new DraftView(draft.ClientKey, draft.Shipment, savedAt);
            }
            catch (Exception error) when (error is JsonException or CryptographicException)
            {
                LogUnreadableDraft(ErrorCodes.DatabaseUnavailable, error);
            }
        }

        await ((IDraftStore)this).ClearAsync(cancellationToken).ConfigureAwait(false);
        return null;
    }

    Task IDraftStore.SaveAsync(DraftInput draft, CancellationToken cancellationToken) => WriteAsync(async context =>
    {
        var content = DataProtector.Protect(JsonSerializer.Serialize(draft));
        var now = time.GetUtcNow().ToUnixTimeMilliseconds();
        if (await context.Drafts.FindAsync([DraftId], cancellationToken).ConfigureAwait(false) is { } row)
            (row.ProtectedContent, row.SavedAtMs) = (content, now);
        else
            context.Drafts.Add(new DraftRow { Id = DraftId, ProtectedContent = content, SavedAtMs = now });
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    });

    Task IDraftStore.ClearAsync(CancellationToken cancellationToken) => WriteAsync(context => context.Drafts.ExecuteDeleteAsync(cancellationToken));

    async Task<CachedLocations?> ILocationCache.GetAsync(string key, CancellationToken cancellationToken)
    {
        var row = await ReadAsync(context => context.Locations.AsNoTracking().FirstOrDefaultAsync(item => item.Key == key, cancellationToken)).ConfigureAwait(false);
        try
        {
            return row is null || JsonSerializer.Deserialize<Location[]>(row.Json) is not { Length: > 0 } items
                ? null
                : new CachedLocations(items, DateTimeOffset.FromUnixTimeMilliseconds(row.StoredAtMs));
        }
        catch (JsonException error)
        {
            throw new AppException(ErrorCodes.DatabaseUnavailable, error);
        }
    }

    Task ILocationCache.SetAsync(string key, IReadOnlyList<Location> items, CancellationToken cancellationToken) => WriteAsync(async context =>
    {
        var json = JsonSerializer.Serialize(items);
        var now = time.GetUtcNow().ToUnixTimeMilliseconds();
        if (await context.Locations.FindAsync([key], cancellationToken).ConfigureAwait(false) is { } row)
            (row.Json, row.StoredAtMs) = (json, now);
        else
            context.Locations.Add(new LocationRow { Key = key, Json = json, StoredAtMs = now });
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    });

    Task ILocationCache.ClearAsync(CancellationToken cancellationToken) => WriteAsync(context => context.Locations.ExecuteDeleteAsync(cancellationToken));

    private static JournalEntry ToEntry(JournalRow row)
    {
        string name;
        try
        {
            name = DataProtector.Unprotect(row.ProtectedBuyerName);
        }
        catch (CryptographicException error)
        {
            throw new AppException(ErrorCodes.DatabaseUnavailable, error);
        }

        return new JournalEntry(row.ClientKey, name, row.Fingerprint, row.MatchKey, row.State, DateTimeOffset.FromUnixTimeMilliseconds(row.StartedAtMs), row.ShipmentId);
    }

    private async Task<bool> IsHealthyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = paths.DatabaseFile, Pooling = false }.ToString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA quick_check;";
            return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is "ok";
        }
        catch (SqliteException error) when (error.SqliteErrorCode is SQLitePCL.raw.SQLITE_CORRUPT or SQLitePCL.raw.SQLITE_NOTADB)
        {
            return false;
        }
        catch (SqliteException error)
        {
            // Kilit ve izin hatası bozulma sayılmaz.
            throw new AppException(ErrorCodes.DatabaseUnavailable, error);
        }
    }

    private async Task<T> ReadAsync<T>(Func<LocalDbContext, Task<T>> read)
    {
        try
        {
            await using var context = new LocalDbContext(_options);
            return await read(context).ConfigureAwait(false);
        }
        catch (Exception error) when (error is SqliteException || AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.DatabaseUnavailable, error);
        }
    }

    private async Task WriteAsync(Func<LocalDbContext, Task> write)
    {
        try
        {
            await using var context = new LocalDbContext(_options);
            await write(context).ConfigureAwait(false);
        }
        catch (Exception error) when (error is SqliteException or DbUpdateException || AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.DatabaseWriteFailed, error);
        }
    }

    [LoggerMessage(LogLevel.Error, "Yerel veri bozuk, dosya yedeklendi. Kod: {Code}")]
    private partial void LogCorrupted(string code);

    [LoggerMessage(LogLevel.Warning, "Taslak okunamadı ve temizlendi. Kod: {Code}")]
    private partial void LogUnreadableDraft(string code, Exception error);
}
