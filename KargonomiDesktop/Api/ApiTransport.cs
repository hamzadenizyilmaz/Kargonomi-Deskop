using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Bridge;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Api;

internal sealed record ApiCall(string Operation, HttpMethod Method, string Route, string Path, Func<HttpContent>? Content = null, string? CandidateKey = null)
{
    public bool IsRead => Method == HttpMethod.Get;
}

internal sealed record ApiReply(byte[] Body, string? MediaType);

public sealed class ApiTransport
{
    public const string ClientName = "kargonomi";
    public const string ApiHost = "app.kargonomi.com.tr";
    private const int RetryBaseDelayMs = 400;
    private static readonly Uri BaseUrl = new($"https://{ApiHost}/api/v1/");
    public const int MaximumResponseBytes = 48 * 1024 * 1024;
    private const int MaximumReadAttempts = 3;
    private static readonly TimeSpan MaximumRetryAfter = TimeSpan.FromSeconds(10);

    private readonly IHttpClientFactory _clients;
    private readonly ICredentialVault _vault;
    private readonly ISettingsStore _settings;
    private readonly INetworkStatus _network;
    private readonly IRequestMonitor _monitor;
    private readonly TimeProvider _time;
    private readonly string _userAgent;

    public ApiTransport(
        IHttpClientFactory clients,
        ICredentialVault vault,
        ISettingsStore settings,
        INetworkStatus network,
        IRequestMonitor monitor,
        IRuntimeInfo runtime,
        TimeProvider time)
    {
        _clients = clients;
        _vault = vault;
        _settings = settings;
        _network = network;
        _monitor = monitor;
        _time = time;
        _userAgent = $"Kargonomi-Desktop/{runtime.AppVersion}";
    }

    internal async Task<ApiReply> SendAsync(ApiCall call, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var attempts = 0;
        int? status = null;
        string? errorCode = null;
        try
        {
            var key = call.CandidateKey ?? _vault.Read();
            if (!_network.IsAvailable)
                throw new AppException(ErrorCodes.NoInternet);

            while (true)
            {
                attempts++;
                try
                {
                    var (reply, code) = await SendOnceAsync(call, key, cancellationToken).ConfigureAwait(false);
                    status = code;
                    return reply;
                }
                catch (AppException error) when (call.IsRead && attempts < MaximumReadAttempts && RetryDelay(error, attempts) is { } delay)
                {
                    await Task.Delay(delay, _time, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (AppException error)
        {
            status = error.HttpStatus;
            errorCode = error.Code;
            throw;
        }
        catch (OperationCanceledException)
        {
            errorCode = ErrorCodes.OperationCancelled;
            throw;
        }
        finally
        {
            _monitor.Record(new RequestTrace(
                _time.GetUtcNow(), call.Operation, call.Method.Method, call.Route, status,
                (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds, attempts, errorCode, CorrelationContext.Current));
        }
    }

    private async Task<(ApiReply Reply, int Status)> SendOnceAsync(ApiCall call, string key, CancellationToken cancellationToken)
    {
        var target = new Uri(BaseUrl, call.Path);
        if (!BaseUrl.IsBaseOf(target))
            throw new AppException(ErrorCodes.OperationBlocked);

        using var request = new HttpRequestMessage(call.Method, target);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd(_userAgent);
        var tracked = call.Content is null ? null : new TrackedContent(call.Content());
        request.Content = tracked;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.Current.TimeoutSeconds), _time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            using var client = _clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, linked.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsByteArrayAsync(linked.Token).ConfigureAwait(false);
            var status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
                throw ApiErrors.FromResponse(response, body, call.IsRead, _time.GetUtcNow());
            if (ApiErrors.FindBusinessError(body) is { } rejected)
                throw new AppException(ErrorCodes.ApiRejected) { HttpStatus = status, ApiMessage = rejected.Message, FieldErrors = rejected.Fields };
            return (new ApiReply(body, response.Content.Headers.ContentType?.MediaType), status);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            throw Transport(ErrorCodes.RequestTimeout, error, call, tracked);
        }
        catch (HttpRequestException error)
        {
            var code = error.HttpRequestError switch
            {
                HttpRequestError.SecureConnectionError => ErrorCodes.SecureConnectionFailed,
                HttpRequestError.ProxyTunnelError => ErrorCodes.ProxyFailed,
                HttpRequestError.ConfigurationLimitExceeded => ErrorCodes.ApiInvalidResponse,
                _ => ErrorCodes.ConnectionFailed,
            };
            var neverSent = error.HttpRequestError is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError
                or HttpRequestError.SecureConnectionError or HttpRequestError.ProxyTunnelError;
            throw neverSent ? new AppException(code, error) : Transport(code, error, call, tracked);
        }
    }

    private static AppException Transport(string code, Exception error, ApiCall call, TrackedContent? content)
    {
        var maybeProcessed = !call.IsRead && (content is null || content.Started);
        return maybeProcessed
            ? new AppException(ErrorCodes.ApiOutcomeUnknown, new AppException(code, error)) { OutcomeUnknown = true }
            : new AppException(code, error);
    }

    private static TimeSpan? RetryDelay(AppException error, int attempt)
    {
        if (error.Code is not (ErrorCodes.ConnectionFailed or ErrorCodes.RequestTimeout or ErrorCodes.ApiUnavailable or ErrorCodes.ApiRateLimited))
            return null;
        if (error.RetryAfter is { } requested)
            return requested <= MaximumRetryAfter ? requested : null;
#pragma warning disable CA5394 // Güvenlikle ilgisi yok.
        var jitter = Random.Shared.Next(0, RetryBaseDelayMs / 2 + 1);
#pragma warning restore CA5394
        return TimeSpan.FromMilliseconds((RetryBaseDelayMs * Math.Pow(2, attempt - 1)) + jitter);
    }
}

internal static class ApiErrors
{
    private const int MaximumMessageLength = 300;

    public static AppException FromResponse(HttpResponseMessage response, byte[] body, bool isRead, DateTimeOffset now)
    {
        var status = (int)response.StatusCode;
        var (message, fields) = ReadBody(body);
        var code = status switch
        {
            401 => ErrorCodes.ApiKeyInvalid,
            403 => ErrorCodes.AccessDenied,
            404 => ErrorCodes.ApiNotFound,
            407 => ErrorCodes.ProxyFailed,
            408 => ErrorCodes.RequestTimeout,
            422 => ErrorCodes.ApiRejected,
            429 => ErrorCodes.ApiRateLimited,
            >= 500 => isRead ? ErrorCodes.ApiUnavailable : ErrorCodes.ApiOutcomeUnknown,
            >= 300 and < 400 => ErrorCodes.ApiInvalidResponse,
            _ => ErrorCodes.ApiFailed,
        };
        var retryAfter = response.Headers.RetryAfter is { } header ? header.Delta ?? header.Date - now : null;
        return new AppException(code)
        {
            HttpStatus = status,
            ApiMessage = message,
            FieldErrors = fields,
            RetryAfter = retryAfter < TimeSpan.Zero ? TimeSpan.Zero : retryAfter,
            OutcomeUnknown = code == ErrorCodes.ApiOutcomeUnknown,
        };
    }

    public static (string? Message, IReadOnlyDictionary<string, string[]> Fields)? FindBusinessError(byte[] body)
    {
        if (!TryParse(body, out var document))
            return null;
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return null;
            var failed = (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.False)
                || (root.TryGetProperty("error", out var error) && error.ValueKind is JsonValueKind.True or JsonValueKind.String && error.ToString().Length > 0)
                || (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any());
            return failed ? ReadBody(body) : null;
        }
    }

    private static (string? Message, IReadOnlyDictionary<string, string[]> Fields) ReadBody(byte[] body)
    {
        var fields = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!TryParse(body, out var document))
            return (null, fields);
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return (null, fields);
            var message = Text(root, "message") ?? Text(root, "error");
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    var messages = field.Value.ValueKind == JsonValueKind.Array
                        ? field.Value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => Clean(item.GetString())).OfType<string>().ToArray()
                        : field.Value.ValueKind == JsonValueKind.String && Clean(field.Value.GetString()) is { } single ? [single] : [];
                    if (messages.Length > 0)
                        fields[FieldName(field.Name)] = messages;
                }
            }

            return (message, fields);
        }
    }

    internal static string FieldName(string apiName)
    {
        var name = apiName;
        foreach (var prefix in (string[])["shipment.", "warehouse."])
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                name = name[prefix.Length..];
        }

        foreach (var party in (string[])["buyer", "sender"])
        {
            if (name.StartsWith(party + "_", StringComparison.Ordinal))
                return $"{party}.{Camel(name[(party.Length + 1)..])}";
        }

        return string.Join('.', name.Split('.').Select(Camel));
    }

    private static string Camel(string snake)
    {
        var parts = snake.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? snake : parts[0] + string.Concat(parts.Skip(1).Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? Clean(value.GetString()) : null;

    private static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var clean = string.Concat(text.Trim().Where(c => !char.IsControl(c)));
        return clean.Length > MaximumMessageLength ? clean[..MaximumMessageLength] : clean;
    }

    private static bool TryParse(byte[] body, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JsonDocument? document)
    {
        document = null;
        if (body.Length == 0 || body.AsSpan().TrimStart(" \t\r\n\uFEFF"u8) is not [(byte)'{', ..])
            return false;
        try
        {
            document = JsonDocument.Parse(body);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
