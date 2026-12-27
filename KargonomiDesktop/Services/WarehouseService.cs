using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Validation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Helpers;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Services;

public sealed class WarehouseService(IKargonomiApi api, LocationService locations, KeyedGate gate)
{
    private static readonly WarehouseInputValidator Validator = new();

    public async Task<WarehouseListView> ListAsync(CancellationToken cancellationToken)
    {
        try
        {
            return new WarehouseListView(Sort(await api.ListWarehousesAsync(cancellationToken).ConfigureAwait(false)), Derived: false);
        }
        catch (AppException error) when (error.Code is ErrorCodes.ApiNotFound or ErrorCodes.ApiFailed or ErrorCodes.ApiInvalidResponse)
        {
            var page = await api.ListShipmentsAsync(1, cancellationToken).ConfigureAwait(false);
            return new WarehouseListView(Sort(page.Items.Select(item => item.Warehouse).OfType<Warehouse>()), Derived: true);
        }
    }

    public async Task CreateAsync(WarehouseInput input, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter("warehouse:create");
        var normalized = Normalize.Warehouse(input);
        Rules.Ensure(Validator, normalized);
        await locations.ResolveAsync(normalized.StateId!.Value, normalized.CityId!.Value, "cityId", cancellationToken).ConfigureAwait(false);
        await api.CreateWarehouseAsync(normalized, CancellationToken.None).ConfigureAwait(false);
    }

    private static Warehouse[] Sort(IEnumerable<Warehouse> items) =>
        [.. items.DistinctBy(item => item.Id).OrderByDescending(item => item.IsMain).ThenBy(item => item.Name, TurkishText.Comparer)];
}
