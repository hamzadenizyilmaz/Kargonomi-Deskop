using System.Text.Json;
using System.Text.Json.Serialization;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Validation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Storage;

public sealed partial class SettingsStore : ISettingsStore, IDisposable
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly AppPaths _paths;
    private readonly ILogger<SettingsStore> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private volatile AppSettings _current;

    public SettingsStore(AppPaths paths, ILogger<SettingsStore> logger)
    {
        _paths = paths;
        _logger = logger;
        _current = Load();
    }

    public AppSettings Current => _current;

    public bool Recovered { get; private set; }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(settings, Options);
            await Task.Run(() => AtomicFile.Write(_paths.SettingsFile, json), cancellationToken).ConfigureAwait(false);
            _current = settings;
            Recovered = false;
        }
        catch (Exception error) when (AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.ConfigSaveFailed, error);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Dispose() => _writeLock.Dispose();

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_paths.SettingsFile))
                return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllBytes(_paths.SettingsFile), Options);
            if (settings is not null && new AppSettingsValidator().Validate(settings).IsValid)
                return settings;
            Quarantine(null);
        }
        catch (JsonException error)
        {
            Quarantine(error);
        }
        catch (Exception error) when (AtomicFile.IsIoFailure(error))
        {
            Recovered = true;
            LogLoadFailure(ErrorCodes.ConfigLoadFailed, error);
        }

        return new AppSettings();
    }

    private void Quarantine(Exception? reason)
    {
        Recovered = true;
        LogLoadFailure(ErrorCodes.ConfigLoadFailed, reason);
        try
        {
            File.Move(_paths.SettingsFile, $"{_paths.SettingsFile}.corrupt", overwrite: true);
        }
        catch (Exception error) when (AtomicFile.IsIoFailure(error))
        {
            LogLoadFailure(ErrorCodes.ConfigLoadFailed, error);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Ayarlar yüklenemedi, varsayılanlar kullanılıyor. Kod: {Code}")]
    private partial void LogLoadFailure(string code, Exception? error);
}
