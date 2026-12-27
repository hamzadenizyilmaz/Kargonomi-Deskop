using System.Collections.Concurrent;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Services;

public sealed class KeyedGate
{
    private readonly ConcurrentDictionary<string, byte> _active = new(StringComparer.Ordinal);

    public bool IsIdle => _active.IsEmpty;

    public IDisposable Enter(string key) =>
        _active.TryAdd(key, 0) ? new Lease(this, key) : throw new AppException(ErrorCodes.ShipmentBusy);

    private sealed class Lease(KeyedGate gate, string key) : IDisposable
    {
        public void Dispose() => gate._active.TryRemove(key, out _);
    }
}
