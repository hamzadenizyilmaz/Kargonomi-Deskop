using System.Globalization;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;
using KargonomiDesktop.Helpers;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Services;

public sealed partial class LocationService(IKargonomiApi api, ILocationCache cache, TimeProvider time, ILogger<LocationService> logger)
{
    public static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(30);
    private const string StatesKey = "states";

    public Task<LocationListView> StatesAsync(bool refresh, CancellationToken cancellationToken) =>
        LoadAsync(StatesKey, refresh, api.ListStatesAsync, cancellationToken);

    public Task<LocationListView> CitiesAsync(long stateId, bool refresh, CancellationToken cancellationToken) =>
        LoadAsync($"cities:{stateId.ToString(CultureInfo.InvariantCulture)}", refresh, token => api.ListCitiesAsync(stateId, token), cancellationToken);

    public async Task<(string State, string City)> ResolveAsync(long stateId, long cityId, string field, CancellationToken cancellationToken)
    {
        var states = await StatesAsync(refresh: false, cancellationToken).ConfigureAwait(false);
        var state = states.Items.FirstOrDefault(item => item.Id == stateId);
        var city = state is null
            ? null
            : (await CitiesAsync(stateId, refresh: false, cancellationToken).ConfigureAwait(false)).Items.FirstOrDefault(item => item.Id == cityId);
        if (state is null || city is null)
        {
            throw new AppException(ErrorCodes.InvalidCity)
            {
                FieldErrors = new Dictionary<string, string[]> { [field] = ["İlçe seçilen ile ait değil."] },
            };
        }

        return (state.Name, city.Name);
    }

    private async Task<LocationListView> LoadAsync(
        string key,
        bool refresh,
        Func<CancellationToken, Task<IReadOnlyList<Location>>> fetch,
        CancellationToken cancellationToken)
    {
        var cached = await ReadCacheAsync(key, cancellationToken).ConfigureAwait(false);
        if (!refresh && cached is not null && time.GetUtcNow() - cached.StoredAt < CacheLifetime)
            return new LocationListView(cached.Items, FromCache: true, cached.StoredAt);

        IReadOnlyList<Location> items;
        try
        {
            items = Sort(await fetch(cancellationToken).ConfigureAwait(false));
        }
        catch (AppException error) when (!refresh && cached is not null)
        {
            LogStaleCache(error.Code);
            return new LocationListView(cached.Items, FromCache: true, cached.StoredAt);
        }

        try
        {
            await cache.SetAsync(key, items, cancellationToken).ConfigureAwait(false);
        }
        catch (AppException error)
        {
            LogCacheFailure(ErrorCodes.CacheFailed, error);
        }

        return new LocationListView(items, FromCache: false, time.GetUtcNow());
    }

    private async Task<CachedLocations?> ReadCacheAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            return await cache.GetAsync(key, cancellationToken).ConfigureAwait(false);
        }
        catch (AppException error)
        {
            LogCacheFailure(ErrorCodes.CacheFailed, error);
            return null;
        }
    }

    private static Location[] Sort(IEnumerable<Location> items) =>
        [.. items.DistinctBy(item => item.Id).OrderBy(item => item.Name, TurkishText.Comparer)];

    [LoggerMessage(LogLevel.Warning, "Canlı lokasyon alınamadı, önbellek kullanıldı. Kod: {Code}")]
    private partial void LogStaleCache(string code);

    [LoggerMessage(LogLevel.Warning, "Lokasyon önbelleği kullanılamadı. Kod: {Code}")]
    private partial void LogCacheFailure(string code, Exception error);
}
