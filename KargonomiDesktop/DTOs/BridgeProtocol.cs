using System.Text.Json;

namespace KargonomiDesktop.DTOs;

public sealed record BridgeRequest
{
    public const int CurrentVersion = 1;
    public const string RequestType = "request";
    public const string CancelType = "cancel";

    public required int Version { get; init; }
    public required string Type { get; init; }
    public required string RequestId { get; init; }
    public string? CorrelationId { get; init; }
    public string? Operation { get; init; }
    public JsonElement? Payload { get; init; }
}

public sealed record BridgeResponse
{
    public string Type { get; init; } = "response";
    public required string RequestId { get; init; }
    public required string CorrelationId { get; init; }
    public required string Operation { get; init; }
    public required bool Success { get; init; }
    public string? ErrorCode { get; init; }
    public string? Message { get; init; }
    public object? Result { get; init; }
    public BridgeError? Error { get; init; }
}

public sealed record BridgeError
{
    public required string ContextCode { get; init; }
    public required string ContextMessage { get; init; }
    public required string UserAction { get; init; }
    public required bool Retryable { get; init; }
    public int? HttpStatus { get; init; }
    public string? ApiMessage { get; init; }
    public required IReadOnlyDictionary<string, string[]> FieldErrors { get; init; }
}

public sealed record BridgeEvent(string Name, object Data)
{
    public string Type { get; init; } = "event";
}

public static class BridgeEvents
{
    public const string ScanProgress = "shipments.scanProgress";
    public const string UpdateProgress = "updates.progress";
    public const string NetworkChanged = "network.changed";
}
