using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Bridge;

public sealed partial class BridgeRouter(ILogger<BridgeRouter> logger)
{
    public const int MaximumMessageLength = 256 * 1024;
    public const int MaximumConcurrency = 32;

    private readonly Dictionary<string, Operation> _operations = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _active = new(StringComparer.Ordinal);

    public void Register(string name, string contextCode, TimeSpan timeout, Func<CancellationToken, Task<object?>> handler) =>
        Add(name, contextCode, timeout, (payload, cancellationToken) =>
            payload is null or { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined }
                ? handler(cancellationToken)
                : throw new AppException(ErrorCodes.BridgeInvalidRequest));

    public void Register<TRequest>(string name, string contextCode, TimeSpan timeout, Func<TRequest, CancellationToken, Task<object?>> handler)
        where TRequest : class =>
        Add(name, contextCode, timeout, (payload, cancellationToken) => handler(ReadPayload<TRequest>(payload), cancellationToken));

    public async Task<string?> HandleAsync(string message)
    {
        if (message.Length > MaximumMessageLength || !TryParse(message, out var request))
        {
            LogRejected(ErrorCodes.BridgeInvalidRequest, "-");
            return null;
        }

        if (request.Type == BridgeRequest.CancelType)
        {
            if (_active.TryGetValue(request.RequestId, out var running))
                await CancelAsync(running).ConfigureAwait(false);
            return null;
        }

        var name = request.Operation ?? string.Empty;
        var correlationId = request.CorrelationId is { } supplied && IdRegex().IsMatch(supplied) ? supplied : Guid.NewGuid().ToString("N");
        BridgeResponse response;
        if (!_operations.TryGetValue(name, out var operation))
        {
            LogRejected(ErrorCodes.OperationBlocked, correlationId);
            response = Failure(request.RequestId, correlationId, "unknown", ErrorCodes.OperationBlocked, new AppException(ErrorCodes.OperationBlocked));
        }
        else
        {
            response = await ExecuteAsync(request, name, correlationId, operation).ConfigureAwait(false);
        }

        return JsonSerializer.Serialize(response, BridgeJson.Options);
    }

    public void CancelAll()
    {
        foreach (var source in _active.Values)
            _ = CancelAsync(source);
    }

    private static async Task CancelAsync(CancellationTokenSource source)
    {
        try
        {
            await source.CancelAsync().ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // İşlem çoktan bitmiş.
            return;
        }
    }

    private async Task<BridgeResponse> ExecuteAsync(BridgeRequest request, string name, string correlationId, Operation operation)
    {
        using var source = new CancellationTokenSource(operation.Timeout);
        if (_active.Count >= MaximumConcurrency || !_active.TryAdd(request.RequestId, source))
            return Failure(request.RequestId, correlationId, name, operation.ContextCode, new AppException(ErrorCodes.BridgeInvalidRequest));

        var started = Stopwatch.GetTimestamp();
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId, ["RequestId"] = request.RequestId, ["Operation"] = name });
        Activity.Current = null;
        CorrelationContext.Current = correlationId;
        try
        {
            var result = await operation.Handler(request.Payload, source.Token).ConfigureAwait(false);
            LogCompleted(name, (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return new BridgeResponse { RequestId = request.RequestId, CorrelationId = correlationId, Operation = name, Success = true, Result = result };
        }
        catch (Exception error)
        {
            var failure = error switch
            {
                AppException known => known,
                OperationCanceledException => new AppException(Stopwatch.GetElapsedTime(started) >= operation.Timeout ? ErrorCodes.RequestTimeout : ErrorCodes.OperationCancelled, error),
                _ => new AppException(ErrorCodes.Unexpected, error),
            };
            Log(name, failure, (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return Failure(request.RequestId, correlationId, name, operation.ContextCode, failure);
        }
        finally
        {
            _active.TryRemove(request.RequestId, out _);
        }
    }

    private static BridgeResponse Failure(string requestId, string correlationId, string operation, string contextCode, AppException error)
    {
        var definition = ErrorCatalog.Get(error.Code);
        return new BridgeResponse
        {
            RequestId = requestId,
            CorrelationId = correlationId,
            Operation = operation,
            Success = false,
            ErrorCode = error.Code,
            Message = definition.UserMessage,
            Error = new BridgeError
            {
                ContextCode = contextCode,
                ContextMessage = ErrorCatalog.Get(contextCode).UserMessage,
                UserAction = definition.UserAction,
                Retryable = definition.Retryable,
                HttpStatus = error.HttpStatus,
                ApiMessage = error.ApiMessage,
                FieldErrors = error.FieldErrors,
            },
        };
    }

    private void Add(string name, string contextCode, TimeSpan timeout, Func<JsonElement?, CancellationToken, Task<object?>> handler)
    {
        _ = ErrorCatalog.Get(contextCode);
        _operations.Add(name, new Operation(contextCode, timeout, handler));
    }

    private static T ReadPayload<T>(JsonElement? payload)
        where T : class
    {
        try
        {
            return payload?.Deserialize<T>(BridgeJson.Options) ?? throw new AppException(ErrorCodes.BridgeInvalidRequest);
        }
        catch (JsonException error)
        {
            throw new AppException(ErrorCodes.BridgeInvalidRequest, error);
        }
    }

    private static bool TryParse(string message, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out BridgeRequest? request)
    {
        request = null;
        try
        {
            if (JsonSerializer.Deserialize<BridgeRequest>(message, BridgeJson.Options) is not { } parsed
                || parsed.Version != BridgeRequest.CurrentVersion
                || parsed.Type is not (BridgeRequest.RequestType or BridgeRequest.CancelType)
                || !IdRegex().IsMatch(parsed.RequestId))
            {
                return false;
            }

            request = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private void Log(string operation, AppException error, int durationMs)
    {
        var level = ErrorCatalog.Get(error.Code).Level;
        LogFailed(level, error.InnerException, operation, error.Code, error.HttpStatus, durationMs);
    }

    [GeneratedRegex("^[A-Za-z0-9-]{8,64}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdRegex();

    [LoggerMessage(LogLevel.Information, "{Operation} tamamlandı. Süre: {DurationMs} ms")]
    private partial void LogCompleted(string operation, int durationMs);

    [LoggerMessage("{Operation} başarısız. Kod: {ErrorCode} HTTP: {HttpStatus} Süre: {DurationMs} ms")]
    private partial void LogFailed(LogLevel level, Exception? error, string operation, string errorCode, int? httpStatus, int durationMs);

    [LoggerMessage(LogLevel.Error, "Arayüz mesajı reddedildi. Kod: {ErrorCode} Correlation: {CorrelationId}")]
    private partial void LogRejected(string errorCode, string correlationId);

    private sealed record Operation(string ContextCode, TimeSpan Timeout, Func<JsonElement?, CancellationToken, Task<object?>> Handler);
}

public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> Value = new();

    public static string Current
    {
        get => Value.Value ?? "-";
        set => Value.Value = value;
    }
}
