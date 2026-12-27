using System.Text.Json;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Bridge;
using KargonomiDesktop.DTOs;

namespace KargonomiDesktop.Hosting;

internal sealed class EventPublisher : IEventPublisher
{
    public event Action<string>? Published;

    public void Publish(BridgeEvent bridgeEvent) => Published?.Invoke(JsonSerializer.Serialize(bridgeEvent, BridgeJson.Options));
}
