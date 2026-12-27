using System.Globalization;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Storage;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

namespace KargonomiDesktop.Logging;

public sealed partial class LogStore(AppPaths paths, Microsoft.Extensions.Logging.ILogger<LogStore> logger) : ILogStore
{
    private const long MaximumFileBytes = 5 * 1024 * 1024;
    private const int MaximumFiles = 20;
    private const string Template = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Version} {SourceContext} {Operation} cid={CorrelationId} rid={RequestId} {Message:lj}{NewLine}{Exception}";

    public string Directory => paths.Logs;

    public long SizeBytes
    {
        get
        {
            try
            {
                // Açık dosyanın dizindeki boyutu güncel değil.
                return Files().Sum(file =>
                {
                    using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    return stream.Length;
                });
            }
            catch (Exception error) when (AtomicFile.IsIoFailure(error))
            {
                throw new AppException(ErrorCodes.FileReadFailed, error);
            }
        }
    }

    public static Logger Create(AppPaths paths, string version) => new LoggerConfiguration()
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Version", version)
        .WriteTo.File(
            new RedactingFormatter(new MessageTemplateTextFormatter(Template, CultureInfo.InvariantCulture)),
            Path.Combine(paths.Logs, "kargonomi-.log"),
            rollingInterval: RollingInterval.Day,
            fileSizeLimitBytes: MaximumFileBytes,
            rollOnFileSizeLimit: true,
            retainedFileCountLimit: MaximumFiles,
            shared: true)
        .CreateLogger();

    public void Clear()
    {
        try
        {
            foreach (var file in Files())
            {
                using (var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    stream.SetLength(0);
                if (file.LastWriteTime.Date < DateTime.Today)
                    file.Delete();
            }
        }
        catch (Exception error) when (AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.FileReadFailed, error);
        }
    }

    public void Prune(int retentionDays)
    {
        var oldest = DateTime.Today.AddDays(-retentionDays);
        foreach (var file in Files().Where(file => file.LastWriteTime < oldest))
        {
            try
            {
                file.Delete();
            }
            catch (Exception error) when (AtomicFile.IsIoFailure(error))
            {
                LogPruneFailure(ErrorCodes.FileReadFailed, error);
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Eski günlük silinemedi. Kod: {Code}")]
    private partial void LogPruneFailure(string code, Exception error);

    private FileInfo[] Files() => new DirectoryInfo(paths.Logs).GetFiles("kargonomi-*.log");

    private sealed class RedactingFormatter(ITextFormatter inner) : ITextFormatter
    {
        public void Format(LogEvent logEvent, TextWriter output)
        {
            using var buffer = new StringWriter(CultureInfo.InvariantCulture);
            inner.Format(logEvent, buffer);
            output.Write(LogRedactor.Redact(buffer.ToString()));
        }
    }
}
