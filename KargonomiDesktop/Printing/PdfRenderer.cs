using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Errors;
using Windows.Data.Pdf;
using Windows.Storage.Streams;

namespace KargonomiDesktop.Printing;

public sealed class PdfRenderer : IPdfRenderer
{
    public const int MaximumPages = 100;
    private const double PdfUnitsPerInch = 96;
    private const double MaximumPixels = 10_000;

    public async Task<IReadOnlyList<byte[]>> RenderAsync(byte[] pdf, int dpi, CancellationToken cancellationToken)
    {
        try
        {
            using var source = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(source.GetOutputStreamAt(0)))
            {
                writer.WriteBytes(pdf);
                await writer.StoreAsync().AsTask(cancellationToken).ConfigureAwait(false);
            }

            var document = await PdfDocument.LoadFromStreamAsync(source).AsTask(cancellationToken).ConfigureAwait(false);
            if (document.PageCount is 0 or > MaximumPages)
                throw new AppException(ErrorCodes.BarcodeInvalid);

            var pages = new List<byte[]>((int)document.PageCount);
            for (var index = 0u; index < document.PageCount; index++)
            {
                using var page = document.GetPage(index);
                var scale = Math.Min(dpi / PdfUnitsPerInch, MaximumPixels / Math.Max(page.Size.Width, page.Size.Height));
                using var output = new InMemoryRandomAccessStream();
                await page.RenderToStreamAsync(output, new PdfPageRenderOptions
                {
                    DestinationWidth = (uint)Math.Max(1, Math.Round(page.Size.Width * scale)),
                    DestinationHeight = (uint)Math.Max(1, Math.Round(page.Size.Height * scale)),
                }).AsTask(cancellationToken).ConfigureAwait(false);
                using var reader = new DataReader(output.GetInputStreamAt(0));
                await reader.LoadAsync((uint)output.Size).AsTask(cancellationToken).ConfigureAwait(false);
                var bytes = new byte[output.Size];
                reader.ReadBytes(bytes);
                pages.Add(bytes);
            }

            return pages;
        }
        catch (Exception error) when (error is not (AppException or OperationCanceledException))
        {
            // Bozuk veya parolalı PDF.
            throw new AppException(ErrorCodes.BarcodeInvalid, error);
        }
    }
}
