namespace KargonomiDesktop.Errors;

public sealed class AppException : Exception
{
    public AppException(string code, Exception? innerException = null)
        : base(ErrorCatalog.Get(code).UserMessage, innerException) => Code = code;

    public string Code { get; }

    public int? HttpStatus { get; init; }

    public string? ApiMessage { get; init; }

    public IReadOnlyDictionary<string, string[]> FieldErrors { get; init; } = new Dictionary<string, string[]>();

    public TimeSpan? RetryAfter { get; init; }

    public bool OutcomeUnknown { get; init; }

    public string? CorrelationId { get; init; }
}
