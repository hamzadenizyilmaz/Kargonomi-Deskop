using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;
using KargonomiDesktop.Helpers;

namespace KargonomiDesktop.Services;

public static class ShipmentFilter
{
    public static IReadOnlyList<Shipment> Apply(IEnumerable<Shipment> source, ShipmentQuery query, TimeZoneInfo zone)
    {
        var needle = TurkishText.Fold(query.Search?.TrimStart('#'));
        var filtered = source.Where(shipment =>
            (query.Status is null || shipment.Status == query.Status)
            && (query.Carrier is null || shipment.CarrierName == query.Carrier)
            && (query.WarehouseId is null || shipment.Warehouse?.Id == query.WarehouseId)
            && InRange(shipment.CreatedAt, query, zone)
            && (needle.Length == 0 || Matches(shipment, needle)));

        IOrderedEnumerable<Shipment> Order<TKey>(Func<Shipment, TKey> key, IComparer<TKey>? comparer = null) =>
            query.Descending ? filtered.OrderByDescending(key, comparer) : filtered.OrderBy(key, comparer);

        var ordered = query.Sort switch
        {
            ShipmentSort.Id => Order(shipment => shipment.Id),
            ShipmentSort.Buyer => Order(shipment => shipment.BuyerName ?? string.Empty, TurkishText.Comparer),
            ShipmentSort.Status => Order(shipment => shipment.StatusLabel, TurkishText.Comparer),
            ShipmentSort.Carrier => Order(shipment => shipment.CarrierName ?? string.Empty, TurkishText.Comparer),
            ShipmentSort.Price => Order(shipment => shipment.RealPrice ?? shipment.EstimatedPrice),
            _ => Order(shipment => shipment.CreatedAt),
        };
        return [.. ordered.ThenByDescending(shipment => shipment.Id)];
    }

    private static bool InRange(DateTimeOffset? createdAt, ShipmentQuery query, TimeZoneInfo zone)
    {
        if (query.From is null && query.To is null)
            return true;
        if (createdAt is not { } value)
            return false;
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, zone).DateTime);
        return (query.From is null || day >= query.From) && (query.To is null || day <= query.To);
    }

    private static bool Matches(Shipment shipment, string needle) =>
        shipment.Id.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(needle, StringComparison.Ordinal)
        || TurkishText.Fold(shipment.BuyerName).Contains(needle, StringComparison.Ordinal)
        || TurkishText.Fold(shipment.TrackingCode).Contains(needle, StringComparison.Ordinal)
        || TurkishText.Fold(shipment.EcommerceOrderNo).Contains(needle, StringComparison.Ordinal);
}
