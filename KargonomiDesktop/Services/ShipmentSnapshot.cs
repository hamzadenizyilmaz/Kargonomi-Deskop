using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Services;

public sealed class ShipmentSnapshot
{
    private readonly Lock _lock = new();
    private Dictionary<long, Shipment>? _items;
    private DateTimeOffset _asOf;
    private int _total;

    public (IReadOnlyList<Shipment> Items, DateTimeOffset AsOf, int Total)? Read()
    {
        lock (_lock)
            return _items is null ? null : ([.. _items.Values], _asOf, _total);
    }

    public void Replace(IReadOnlyDictionary<long, Shipment> items, int total, DateTimeOffset asOf)
    {
        lock (_lock)
        {
            _items = new Dictionary<long, Shipment>(items);
            _total = total;
            _asOf = asOf;
        }
    }

    public void Upsert(Shipment shipment)
    {
        lock (_lock)
        {
            if (_items is null)
                return;
            if (!_items.ContainsKey(shipment.Id))
                _total++;
            _items[shipment.Id] = shipment;
        }
    }

    public void Remove(long id)
    {
        lock (_lock)
        {
            if (_items?.Remove(id) == true)
                _total--;
        }
    }

    public void Clear()
    {
        lock (_lock)
            _items = null;
    }
}
