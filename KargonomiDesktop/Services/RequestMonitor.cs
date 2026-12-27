using System.Net.NetworkInformation;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Services;

public sealed class RequestMonitor : IRequestMonitor
{
    private const int Capacity = 200;
    private readonly Lock _lock = new();
    private readonly Queue<RequestTrace> _recent = new();
    private RequestTrace? _lastSuccess;
    private RequestTrace? _lastError;

    public IReadOnlyList<RequestTrace> Recent
    {
        get
        {
            lock (_lock)
                return [.. _recent];
        }
    }

    public DateTimeOffset? LastSuccessAt => _lastSuccess?.At;
    public int? LastLatencyMs => _lastSuccess?.DurationMs;
    public string? LastErrorCode => _lastError?.ErrorCode;
    public DateTimeOffset? LastErrorAt => _lastError?.At;

    public void Record(RequestTrace trace)
    {
        lock (_lock)
        {
            _recent.Enqueue(trace);
            if (_recent.Count > Capacity)
                _recent.Dequeue();
            if (trace.ErrorCode is null)
                _lastSuccess = trace;
            else if (trace.ErrorCode != ErrorCodes.OperationCancelled)
                _lastError = trace;
        }
    }
}

public sealed class NetworkStatus : INetworkStatus
{
    public bool IsAvailable => NetworkInterface.GetIsNetworkAvailable();
}
