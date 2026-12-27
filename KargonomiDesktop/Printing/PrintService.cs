using System.ComponentModel;
using System.Drawing;
using System.Drawing.Printing;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Printing;

public sealed class PrintService(IPdfRenderer renderer) : IPrintService
{
    private const int PrintDpi = 300;

    internal string? OutputFile { get; set; }

    public IReadOnlyList<PrinterView> List()
    {
        try
        {
            var defaultName = new PrinterSettings().PrinterName;
            return [.. PrinterSettings.InstalledPrinters.Cast<string>().Order(StringComparer.CurrentCultureIgnoreCase).Select(name => new PrinterView(name, name == defaultName))];
        }
        catch (Exception error) when (error is Win32Exception or InvalidPrinterException)
        {
            throw new AppException(ErrorCodes.PrinterAccessFailed, error);
        }
    }

    public async Task PrintAsync(byte[] pdf, string printer, int copies, string documentName, CancellationToken cancellationToken)
    {
        var pages = await renderer.RenderAsync(pdf, PrintDpi, cancellationToken).ConfigureAwait(false);
        await Task.Run(() => Print(pages, printer, copies, documentName, cancellationToken), CancellationToken.None).ConfigureAwait(false);
    }

    private void Print(IReadOnlyList<byte[]> pages, string printer, int copies, string documentName, CancellationToken cancellationToken)
    {
        using var document = new PrintDocument { DocumentName = documentName, PrintController = new StandardPrintController() };
        document.PrinterSettings.PrinterName = printer;
        if (!document.PrinterSettings.IsValid)
            throw new AppException(ErrorCodes.PrinterNotFound);
        document.PrinterSettings.Copies = (short)copies;
        if (OutputFile is not null)
        {
            document.PrinterSettings.PrintToFile = true;
            document.PrinterSettings.PrintFileName = OutputFile;
        }

        document.OriginAtMargins = false;
        var index = 0;
        document.QueryPageSettings += (_, e) =>
        {
            using var image = Load(pages[index]);
            e.PageSettings.Landscape = image.Width > image.Height;
        };
        document.PrintPage += (_, e) =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                e.Cancel = true;
                return;
            }

            using var image = Load(pages[index]);
            e.Graphics!.DrawImage(image, Fit(image.Size, e.PageSettings.PrintableArea, e.PageSettings.Landscape));
            e.HasMorePages = ++index < pages.Count;
        };

        try
        {
            document.Print();
        }
        catch (InvalidPrinterException error)
        {
            throw new AppException(ErrorCodes.PrinterAccessFailed, error);
        }
        catch (Win32Exception error)
        {
            throw new AppException(ErrorCodes.PrintStartFailed, error);
        }

        if (cancellationToken.IsCancellationRequested && index < pages.Count)
            throw new AppException(ErrorCodes.PrintCancelled);
    }

    internal static RectangleF Fit(Size pixels, RectangleF printable, bool landscape)
    {
        var available = landscape ? new SizeF(printable.Height, printable.Width) : printable.Size;
        var width = pixels.Width * 100f / PrintDpi;
        var height = pixels.Height * 100f / PrintDpi;
        var scale = Math.Min(1f, Math.Min(available.Width / width, available.Height / height));
        return new RectangleF(0, 0, width * scale, height * scale);
    }

    private static Bitmap Load(byte[] png)
    {
        using var stream = new MemoryStream(png);
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }
}
