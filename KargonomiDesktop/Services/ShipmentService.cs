using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Validation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;
using KargonomiDesktop.Helpers;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Services;

public sealed partial class ShipmentService(
    IKargonomiApi api,
    IOperationJournal journal,
    LocationService locations,
    ShipmentSnapshot snapshot,
    KeyedGate gate,
    IEventPublisher events,
    TimeProvider time,
    ILogger<ShipmentService> logger) : IDisposable
{
    private const int SnapshotPageSize = 50;

    public const int MaximumScanPages = 1000;
    private const int MaximumReconcilePages = 5;

    private static readonly ShipmentInputValidator Validator = new();
    private readonly SemaphoreSlim _scanLock = new(1, 1);

    public void Dispose() => _scanLock.Dispose();

    public async Task<ShipmentListView> QueryAsync(ShipmentQuery query, CancellationToken cancellationToken)
    {
        if (query.Scope == QueryScope.All)
        {
            var data = snapshot.Read();
            if (data is null)
            {
                await ScanAsync(cancellationToken).ConfigureAwait(false);
                data = snapshot.Read();
            }

            var (items, asOf, total) = data ?? throw new AppException(ErrorCodes.OperationCancelled);
            var matched = ShipmentFilter.Apply(items, query, time.LocalTimeZone);
            var lastPage = Math.Max(1, (matched.Count + SnapshotPageSize - 1) / SnapshotPageSize);
            var page = Math.Clamp(query.Page, 1, lastPage);
            return new ShipmentListView
            {
                Items = [.. matched.Skip((page - 1) * SnapshotPageSize).Take(SnapshotPageSize)],
                Scope = QueryScope.All,
                Page = page,
                LastPage = lastPage,
                Matched = matched.Count,
                Total = total,
                AsOf = asOf,
                Carriers = Carriers(items),
            };
        }

        var live = await api.ListShipmentsAsync(Math.Max(1, query.Page), cancellationToken).ConfigureAwait(false);
        var filtered = ShipmentFilter.Apply(live.Items, query, time.LocalTimeZone);
        return new ShipmentListView
        {
            Items = filtered,
            Scope = QueryScope.Page,
            Page = live.Page,
            LastPage = live.LastPage,
            Matched = filtered.Count,
            Total = live.Total,
            AsOf = time.GetUtcNow(),
            Carriers = Carriers(live.Items),
        };
    }

    public async Task<IReadOnlyList<Shipment>> SelectAsync(ShipmentQuery query, CancellationToken cancellationToken)
    {
        var first = await QueryAsync(query, cancellationToken).ConfigureAwait(false);
        return query.Scope == QueryScope.Page
            ? first.Items
            : ShipmentFilter.Apply(snapshot.Read()?.Items ?? [], query, time.LocalTimeZone);
    }

    public async Task<ScanView> ScanAsync(CancellationToken cancellationToken)
    {
        await _scanLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var items = new Dictionary<long, Shipment>();
            var page = 1;
            int lastPage;
            int total;
            do
            {
                var result = await api.ListShipmentsAsync(page, cancellationToken).ConfigureAwait(false);
                foreach (var shipment in result.Items)
                    items[shipment.Id] = shipment;
                lastPage = result.LastPage;
                total = result.Total;
                events.Publish(new BridgeEvent(BridgeEvents.ScanProgress, new ScanProgress(page, lastPage, items.Count)));
                page++;
            }
            while (page <= Math.Min(lastPage, MaximumScanPages));

            var asOf = time.GetUtcNow();
            snapshot.Replace(items, total, asOf);
            return new ScanView(items.Count, total, lastPage <= MaximumScanPages, asOf);
        }
        finally
        {
            _scanLock.Release();
        }
    }

    public async Task<DashboardView> DashboardAsync(CancellationToken cancellationToken)
    {
        var first = await api.ListShipmentsAsync(1, cancellationToken).ConfigureAwait(false);
        var now = time.GetUtcNow();
        var scanned = snapshot.Read();
        var counted = scanned?.Items ?? first.Items;
        return new DashboardView
        {
            Total = first.Total,
            Recent = [.. first.Items.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Take(10)],
            Counted = counted.Count,
            Complete = counted.Count >= first.Total,
            Distribution =
            [
                .. counted
                    .GroupBy(item => (item.Status, item.StatusLabel, item.StatusGroup))
                    .Select(group => new StatusCount(group.Key.Status, group.Key.StatusLabel, group.Key.StatusGroup, group.Count()))
                    .OrderByDescending(item => item.Count),
            ],
            AsOf = now,
            DistributionAsOf = scanned?.AsOf ?? now,
        };
    }

    public async Task<Shipment> GetAsync(long id, CancellationToken cancellationToken)
    {
        var shipment = await api.GetShipmentAsync(id, cancellationToken).ConfigureAwait(false);
        snapshot.Upsert(shipment);
        return shipment;
    }

    public async Task<ShipmentPreview> PreviewAsync(ShipmentInput input, CancellationToken cancellationToken)
    {
        var (normalized, senderPlace, buyerPlace) = await PrepareAsync(input, cancellationToken).ConfigureAwait(false);
        var packages = normalized.Packages ?? [];
        return new ShipmentPreview(normalized, packages.Count, packages.Sum(Desi), senderPlace, buyerPlace);
    }

    public async Task<bool> IsCompletedAsync(string clientKey, CancellationToken cancellationToken) =>
        await journal.FindAsync(clientKey, cancellationToken).ConfigureAwait(false) is { State: PendingState.Completed };

    public async Task<Shipment> CreateAsync(CreateShipmentRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.ClientKey, out _))
            throw new AppException(ErrorCodes.BridgeInvalidRequest);

        using var lease = gate.Enter($"create:{request.ClientKey}");
        var (input, _, _) = await PrepareAsync(request.Shipment, cancellationToken).ConfigureAwait(false);
        var fingerprint = Hash(JsonSerializer.Serialize(input));
        using var contentLease = gate.Enter($"content:{fingerprint}");

        var existing = await journal.FindAsync(request.ClientKey, cancellationToken).ConfigureAwait(false);
        if (existing is { State: PendingState.Completed, ShipmentId: { } createdId })
        {
            // Anahtar aynı ama içerik farklı: yeni gönderi.
            return existing.Fingerprint == fingerprint
                ? await GetAsync(createdId, cancellationToken).ConfigureAwait(false)
                : throw new AppException(ErrorCodes.BridgeInvalidRequest);
        }

        existing ??= await journal.FindOpenByFingerprintAsync(fingerprint, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
            throw new AppException(ErrorCodes.ApiOutcomeUnknown) { OutcomeUnknown = true };

        var buyer = input.Buyer!;
        await journal.AddAsync(
            new JournalEntry(request.ClientKey, buyer.Name!, fingerprint, MatchKey(buyer.Name, buyer.Phone, buyer.Address, input.Packages!.Count), PendingState.InFlight, time.GetUtcNow(), null),
            cancellationToken).ConfigureAwait(false);

        // İstek yola çıkıyor, artık iptal edilemez.
        Shipment created;
        try
        {
            created = await api.CreateShipmentAsync(input, CancellationToken.None).ConfigureAwait(false);
        }
        catch (AppException error) when (!error.OutcomeUnknown)
        {
            await journal.RemoveAsync(request.ClientKey, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        catch
        {
            await journal.SetStateAsync(request.ClientKey, PendingState.Uncertain, null, CancellationToken.None).ConfigureAwait(false);
            throw;
        }

        try
        {
            await journal.SetStateAsync(request.ClientKey, PendingState.Completed, created.Id, CancellationToken.None).ConfigureAwait(false);
        }
        catch (AppException error)
        {
            // Gönderi oluştu, yerel kayıt sonraki açılışta kapatılır.
            LogJournalFailure(error.Code, error);
        }

        snapshot.Upsert(created);
        return created;
    }

    public async Task<IReadOnlyList<PendingView>> PendingAsync(CancellationToken cancellationToken) =>
        [.. (await journal.ListOpenAsync(cancellationToken).ConfigureAwait(false))
            .Where(entry => entry.State == PendingState.Uncertain)
            .Select(entry => new PendingView(entry.ClientKey, entry.BuyerName, entry.State, entry.StartedAt, entry.ShipmentId))];

    public async Task<ReconcileView> ReconcileAsync(string clientKey, CancellationToken cancellationToken)
    {
        var entry = await journal.FindAsync(clientKey, cancellationToken).ConfigureAwait(false)
            ?? throw new AppException(ErrorCodes.ApiNotFound);
        if (entry.State == PendingState.Completed)
            return new ReconcileView(true, entry.ShipmentId);

        // Saat farkı payı.
        var earliest = entry.StartedAt - TimeSpan.FromMinutes(5);
        var buyerName = TurkishText.Fold(entry.BuyerName);
        for (var page = 1; page <= MaximumReconcilePages; page++)
        {
            var result = await api.ListShipmentsAsync(page, cancellationToken).ConfigureAwait(false);
            foreach (var candidate in result.Items.Where(item => (item.CreatedAt is null || item.CreatedAt >= earliest) && TurkishText.Fold(item.BuyerName) == buyerName))
            {
                var detail = candidate.Buyer?.Address is null
                    ? await api.GetShipmentAsync(candidate.Id, cancellationToken).ConfigureAwait(false)
                    : candidate;
                var packageCount = detail.Packages.Count > 0 ? detail.Packages.Count : detail.PackageCount ?? 0;
                if (MatchKey(detail.Buyer?.Name ?? detail.BuyerName, detail.Buyer?.Phone, detail.Buyer?.Address, packageCount) != entry.MatchKey)
                    continue;
                await journal.SetStateAsync(clientKey, PendingState.Completed, detail.Id, cancellationToken).ConfigureAwait(false);
                return new ReconcileView(true, detail.Id);
            }

            if (page >= result.LastPage || result.Items.All(item => item.CreatedAt < earliest))
                break;
        }

        return new ReconcileView(false, null);
    }

    public Task DismissPendingAsync(string clientKey, CancellationToken cancellationToken) => journal.RemoveAsync(clientKey, cancellationToken);

    public async Task<Shipment> UpdateAsync(long id, ShipmentInput input, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(Key(id));
        var (next, senderPlace, buyerPlace) = await PrepareAsync(input, cancellationToken).ConfigureAwait(false);
        var current = await RequireAsync(id, actions => actions.Edit, cancellationToken).ConfigureAwait(false);

        if (SenderChanged(current, next, senderPlace) || PackagesChanged(current, next))
        {
            await api.ReplaceShipmentAsync(id, next, CancellationToken.None).ConfigureAwait(false);
        }
        else
        {
            var changes = BuyerChanges(current, next.Buyer!, buyerPlace);
            if (changes == new PartyInput())
                return current;
            await api.PatchShipmentAsync(id, changes, CancellationToken.None).ConfigureAwait(false);
        }

        return await GetAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(Key(id));
        await RequireAsync(id, actions => actions.Delete, cancellationToken).ConfigureAwait(false);
        await api.DeleteShipmentAsync(id, CancellationToken.None).ConfigureAwait(false);
        snapshot.Remove(id);
    }

    public async Task<CancellationResult> CancelAsync(long id, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(Key(id));
        await RequireAsync(id, actions => actions.Cancel, cancellationToken).ConfigureAwait(false);
        return await api.CancelShipmentAsync(id, CancellationToken.None).ConfigureAwait(false);
    }

    internal async Task<Shipment> RequireAsync(long id, Func<ShipmentActions, bool> allowed, CancellationToken cancellationToken)
    {
        var current = await GetAsync(id, cancellationToken).ConfigureAwait(false);
        return allowed(current.Actions) ? current : throw new AppException(ErrorCodes.ShipmentStatusNotAllowed);
    }

    internal static string Key(long id) => $"shipment:{id.ToString(CultureInfo.InvariantCulture)}";

    private async Task<(ShipmentInput Input, string? SenderPlace, string BuyerPlace)> PrepareAsync(ShipmentInput input, CancellationToken cancellationToken)
    {
        var normalized = Normalize.Shipment(input);
        Rules.Ensure(Validator, normalized);
        var buyer = await locations.ResolveAsync(normalized.Buyer!.StateId!.Value, normalized.Buyer.CityId!.Value, "buyer.cityId", cancellationToken).ConfigureAwait(false);
        string? senderPlace = null;
        if (normalized.Sender is { } sender)
        {
            var place = await locations.ResolveAsync(sender.StateId!.Value, sender.CityId!.Value, "sender.cityId", cancellationToken).ConfigureAwait(false);
            senderPlace = $"{place.State} / {place.City}";
        }

        return (normalized, senderPlace, $"{buyer.State} / {buyer.City}");
    }

    private static bool SenderChanged(Shipment current, ShipmentInput next, string? place)
    {
        if (next.WarehouseId is not null)
            return current.Warehouse?.Id != next.WarehouseId;
        var sender = next.Sender!;
        var old = current.Sender;
        return old is null || current.Warehouse is not null
            || !Same(old.Name, sender.Name) || InputNormalizer.Phone(old.Phone) != sender.Phone || !Same(old.Email, sender.Email)
            || !Same(old.Address, sender.Address) || !Same(old.TaxNumber, sender.TaxNumber) || !Same(old.TaxPlace, sender.TaxPlace)
            || TurkishText.Fold($"{old.State} / {old.City}") != TurkishText.Fold(place);
    }

    private static bool PackagesChanged(Shipment current, ShipmentInput next)
    {
        var packages = next.Packages!;
        return packages.Count != current.Packages.Count
            || packages.Zip(current.Packages).Any(pair =>
                Desi(pair.First) != pair.Second.Desi || !Same(pair.Second.Content, pair.First.Content) || !Same(pair.Second.Barcode, pair.First.Barcode));
    }

    private static PartyInput BuyerChanges(Shipment current, PartyInput next, string place)
    {
        var old = current.Buyer;
        string? Changed(string? before, string? after) => Same(before, after) ? null : after ?? string.Empty;
        var placeChanged = TurkishText.Fold($"{old?.State} / {old?.City}") != TurkishText.Fold(place);
        return new PartyInput
        {
            Name = Changed(old?.Name ?? current.BuyerName, next.Name),
            Email = Changed(old?.Email, next.Email),
            Phone = InputNormalizer.Phone(old?.Phone) == next.Phone ? null : next.Phone,
            TaxNumber = Changed(old?.TaxNumber, next.TaxNumber),
            TaxPlace = Changed(old?.TaxPlace, next.TaxPlace),
            Address = Changed(old?.Address, next.Address),
            StateId = placeChanged ? next.StateId : null,
            CityId = placeChanged ? next.CityId : null,
        };
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(InputNormalizer.Optional(left), InputNormalizer.Optional(right), StringComparison.Ordinal);

    private static decimal Desi(PackageInput package) => InputNormalizer.TryDecimal(package.Desi, out var desi) ? desi : 0;

    private static IReadOnlyList<string> Carriers(IEnumerable<Shipment> items) =>
        [.. items.Select(item => item.CarrierName).OfType<string>().Distinct(StringComparer.Ordinal).Order(TurkishText.Comparer)];

    internal static string MatchKey(string? name, string? phone, string? address, int packageCount) =>
        Hash(string.Join('|', TurkishText.Fold(name), InputNormalizer.Phone(phone), string.Join(' ', TurkishText.Fold(address).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), packageCount.ToString(CultureInfo.InvariantCulture)));

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    [LoggerMessage(LogLevel.Error, "Oluşan gönderinin yerel kaydı kapatılamadı. Kod: {Code}")]
    private partial void LogJournalFailure(string code, Exception error);
}
