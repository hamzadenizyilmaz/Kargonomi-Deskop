using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Errors;

public sealed record ErrorDefinition(string Code, string UserMessage, string UserAction, LogLevel Level = LogLevel.Warning, bool Retryable = false);
