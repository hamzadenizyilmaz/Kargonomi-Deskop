using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Services;

public sealed class ExportService(ShipmentService shipments, IDesktopShell shell, IFileWriter files, TimeProvider time)
{
    private static readonly string[] Headers =
        ["Gönderi No", "Alıcı", "Durum", "Kargo Firması", "Takip No", "Paket", "Tahmini Fiyat", "Gerçek Fiyat", "Depo", "Sipariş No", "Oluşturulma"];

    public async Task<SaveView> ExportAsync(ExportRequest request, CancellationToken cancellationToken)
    {
        var items = await shipments.SelectAsync(request.Query, cancellationToken).ConfigureAwait(false);
        var (extension, label) = request.Format == ExportFormat.Csv ? ("csv", "CSV") : ("xlsx", "Excel");
        var stamp = time.GetLocalNow().ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
        var path = await shell.PickSavePathAsync($"gonderiler-{stamp}.{extension}", label, extension).ConfigureAwait(false);
        if (path is null)
            return new SaveView(false, null);
        var rows = items.Select(ToRow);
        var content = request.Format == ExportFormat.Csv ? ToCsv(rows) : ToXlsx(rows);
        await files.WriteAsync(path, content, cancellationToken).ConfigureAwait(false);
        return new SaveView(true, Path.GetFileName(path));
    }

    private object?[] ToRow(Shipment item) =>
    [
        item.Id, item.BuyerName, item.StatusLabel, item.CarrierName, item.TrackingCode, item.PackageCount,
        item.EstimatedPrice, item.RealPrice, item.Warehouse?.Name, item.EcommerceOrderNo,
        item.CreatedAt is { } created ? TimeZoneInfo.ConvertTime(created, time.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : null,
    ];

    internal static byte[] ToCsv(IEnumerable<object?[]> rows)
    {
        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        var builder = new StringBuilder();
        foreach (var row in rows.Prepend(Headers))
            builder.AppendJoin(';', row.Select(cell => CsvCell(cell, turkish))).Append("\r\n");
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(builder.ToString())];
    }

    private static string CsvCell(object? value, CultureInfo culture)
    {
        var text = value switch
        {
            null => string.Empty,
            string plain => NeutralizeFormula(plain),
            IFormattable number => number.ToString(null, culture),
            _ => value.ToString() ?? string.Empty,
        };
        return text.AsSpan().IndexOfAny(";\"\r\n") >= 0 ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : text;
    }

    internal static string NeutralizeFormula(string text)
    {
        var trimmed = text.TrimStart();
        return trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@' || text.StartsWith('\t') || text.StartsWith('\r') ? $"'{text}" : text;
    }

    internal static byte[] ToXlsx(IEnumerable<object?[]> rows)
    {
        const string content = "http://schemas.openxmlformats.org/package/2006/content-types";
        const string relationships = "http://schemas.openxmlformats.org/package/2006/relationships";
        const string office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddText(archive, "[Content_Types].xml", $"""<Types xmlns="{content}"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");
            AddText(archive, "_rels/.rels", $"""<Relationships xmlns="{relationships}"><Relationship Id="rId1" Type="{office}/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            AddText(archive, "xl/workbook.xml", $"""<workbook xmlns="{sheet}" xmlns:r="{office}"><sheets><sheet name="Gönderiler" sheetId="1" r:id="rId1"/></sheets></workbook>""");
            AddText(archive, "xl/_rels/workbook.xml.rels", $"""<Relationships xmlns="{relationships}"><Relationship Id="rId1" Type="{office}/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");

            using var entry = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal).Open();
            using var writer = XmlWriter.Create(entry, new XmlWriterSettings { Encoding = new UTF8Encoding(false), CheckCharacters = false });
            writer.WriteStartElement("worksheet", sheet);
            writer.WriteStartElement("sheetData", sheet);
            foreach (var row in rows.Prepend(Headers))
            {
                writer.WriteStartElement("row", sheet);
                foreach (var cell in row)
                    WriteCell(writer, sheet, cell);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        return stream.ToArray();
    }

    private static void WriteCell(XmlWriter writer, string ns, object? value)
    {
        writer.WriteStartElement("c", ns);
        if (value is string text)
        {
            writer.WriteAttributeString("t", "inlineStr");
            writer.WriteStartElement("is", ns);
            writer.WriteStartElement("t", ns);
            writer.WriteAttributeString("xml", "space", null, "preserve");
            writer.WriteString(string.Concat(text.Where(XmlConvert.IsXmlChar)));
            writer.WriteEndElement();
            writer.WriteEndElement();
        }
        else if (value is IFormattable number)
        {
            writer.WriteElementString("v", ns, number.ToString(null, CultureInfo.InvariantCulture));
        }

        writer.WriteEndElement();
    }

    private static void AddText(ZipArchive archive, string name, string xml)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        writer.Write("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        writer.Write(xml);
    }
}
