using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Storage;

internal static class AtomicFile
{
    public static void Write(string path, ReadOnlySpan<byte> content)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public static bool IsIoFailure(Exception error) => error is IOException or UnauthorizedAccessException or System.Security.SecurityException;
}

public sealed class FileWriter : IFileWriter
{
    public async Task WriteAsync(string path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Run(() => AtomicFile.Write(path, content.Span), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (AtomicFile.IsIoFailure(error))
        {
            throw new AppException(ErrorCodes.FileSaveFailed, error);
        }
    }
}
