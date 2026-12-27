using System.Globalization;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Services;

public sealed class BarcodeService(IKargonomiApi api, IPdfRenderer renderer, IPrintService printing, IDesktopShell shell, IFileWriter files, TimeProvider time)
{
    public const int MaximumDocuments = 5;
    public const int MaximumBatch = 50;
    public const int PreviewDpi = 144;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();
    private readonly LinkedList<Document> _documents = new();

    public async Task<BarcodeView> LoadAsync(long shipmentId, BarcodeOptions options, CancellationToken cancellationToken)
    {
        var pdf = await api.GetBarcodePdfAsync(shipmentId, options, cancellationToken).ConfigureAwait(false);
        var pages = await renderer.RenderAsync(pdf, PreviewDpi, cancellationToken).ConfigureAwait(false);
        var document = new Document(Guid.NewGuid().ToString("N"), shipmentId, pdf, pages, time.GetUtcNow());
        lock (_lock)
        {
            Prune();
            _documents.AddFirst(document);
            while (_documents.Count > MaximumDocuments)
                _documents.RemoveLast();
        }

        var urls = pages.Select((_, index) => $"/barcode/{document.Id}/{index.ToString(CultureInfo.InvariantCulture)}.png").ToArray();
        return new BarcodeView(document.Id, shipmentId, pages.Count, urls, pdf.LongLength);
    }

    public byte[]? GetPage(string documentId, int page)
    {
        var document = Find(documentId);
        return document is not null && page >= 0 && page < document.Pages.Count ? document.Pages[page] : null;
    }

    public async Task<SaveView> SaveAsync(string documentId, CancellationToken cancellationToken)
    {
        var document = Find(documentId) ?? throw new AppException(ErrorCodes.BarcodeInvalid);
        var suggested = $"barkod-{document.ShipmentId.ToString(CultureInfo.InvariantCulture)}.pdf";
        var path = await shell.PickSavePathAsync(suggested, "PDF", "pdf").ConfigureAwait(false);
        if (path is null)
            return new SaveView(false, null);
        await files.WriteAsync(path, document.Pdf, cancellationToken).ConfigureAwait(false);
        return new SaveView(true, Path.GetFileName(path));
    }

    public async Task<PrintView> PrintAsync(PrintRequest request, AppSettings settings, CancellationToken cancellationToken)
    {
        var ids = request.ShipmentIds.Distinct().ToArray();
        if (ids.Length is 0 or > MaximumBatch || request.Copies is < 1 or > 20)
            throw new AppException(ErrorCodes.InvalidInput);

        var printers = printing.List();
        var requested = request.Printer ?? settings.DefaultPrinter;
        var printer = (requested is null ? printers.FirstOrDefault(item => item.IsDefault) : printers.FirstOrDefault(item => item.Name == requested))
            ?? throw new AppException(ErrorCodes.PrinterNotFound);

        var results = new List<PrintItem>(ids.Length);
        foreach (var id in ids)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                results.Add(Failed(id, ErrorCodes.PrintCancelled));
                continue;
            }

            try
            {
                var pdf = await api.GetBarcodePdfAsync(id, request.Options ?? settings.Barcode, cancellationToken).ConfigureAwait(false);
                await printing.PrintAsync(pdf, printer.Name, request.Copies, $"Barkod {id.ToString(CultureInfo.InvariantCulture)}", cancellationToken).ConfigureAwait(false);
                results.Add(new PrintItem(id, true, null, null));
            }
            catch (AppException error)
            {
                results.Add(Failed(id, error.Code));
            }
            catch (OperationCanceledException)
            {
                results.Add(Failed(id, ErrorCodes.PrintCancelled));
            }
        }

        return new PrintView(results, printer.Name);
    }

    public void Clear()
    {
        lock (_lock)
            _documents.Clear();
    }

    private static PrintItem Failed(long id, string code) => new(id, false, code, ErrorCatalog.Get(code).UserMessage);

    private Document? Find(string id)
    {
        lock (_lock)
        {
            Prune();
            return _documents.FirstOrDefault(document => document.Id == id);
        }
    }

    private void Prune()
    {
        var oldest = time.GetUtcNow() - Lifetime;
        while (_documents.Last is { } last && last.Value.LoadedAt < oldest)
            _documents.RemoveLast();
    }

    private sealed record Document(string Id, long ShipmentId, byte[] Pdf, IReadOnlyList<byte[]> Pages, DateTimeOffset LoadedAt);
}
