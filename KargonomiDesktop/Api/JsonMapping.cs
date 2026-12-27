using System.Globalization;
using System.Text.Json;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Api;

internal static class JsonMapping
{
    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    public static T Read<T>(byte[] body, Func<JsonElement, T> map)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return map(document.RootElement);
        }
        catch (JsonException error)
        {
            throw new AppException(ErrorCodes.ApiInvalidResponse, error);
        }
    }

    public static ShipmentPage Page(JsonElement root)
    {
        var meta = Object(root, "meta") ?? throw Invalid();
        var items = Items(root).Select(Shipment).ToArray();
        var page = Int(meta, "current_page") ?? throw Invalid();
        var last = Int(meta, "last_page") ?? throw Invalid();
        var total = Int(meta, "total") ?? throw Invalid();
        if (page < 1 || last < 1 || total < 0)
            throw Invalid();
        return new ShipmentPage(items, page, last, Int(meta, "per_page") ?? 50, total);
    }

    public static Shipment ShipmentRoot(JsonElement root) =>
        Shipment(Object(root, "data") ?? (Long(root, "id") is null ? Object(root, "shipment") : null) ?? root);

    public static Shipment Shipment(JsonElement json)
    {
        var id = Long(json, "id");
        var status = Text(json, "status");
        if (id is not > 0 || status is null)
            throw Invalid();
        var info = ShipmentStatus.Resolve(status, Text(json, "status_label"));
        var pricing = Object(json, "pricing");
        return new Shipment
        {
            Id = id.Value,
            Status = status,
            StatusLabel = info.Label,
            StatusGroup = info.Group,
            Actions = ShipmentActions.For(status),
            CarrierOrderId = Text(json, "shipping_webservice_order_id"),
            CarrierBarcode = Text(json, "shipping_webservice_barcode"),
            TrackingCode = Text(json, "shipping_webservice_tracking_code"),
            CarrierName = Text(json, "shipping_provider_name"),
            OrderBarcode = Text(json, "barcode_of_order_id"),
            EcommerceOrderNo = Text(json, "ecommerce_provider_order_no"),
            EcommerceProvider = Text(json, "ecommerce_provider"),
            PackageCount = Int(json, "package_count"),
            EstimatedPrice = Money(json, pricing, "estimated_price"),
            RealPrice = Money(json, pricing, "real_price"),
            ExtraPrice = Money(json, pricing, "extra_shipping_price"),
            PriceDifference = pricing is { } detail ? Number(detail, "price_diff") : null,
            BuyerName = Text(json, "buyer_name") ?? (Object(json, "buyer") is { } buyer ? Text(buyer, "buyer_name") : null),
            CreatedAt = Date(json, "created_at"),
            UpdatedAt = Date(json, "updated_at"),
            CarrierCreatedAt = Date(json, "shipping_webservice_created_at"),
            HandedOverAt = Date(json, "delivery_date_to_shipment_office"),
            DeliveredAt = Date(json, "shipping_provider_customer_delivery_date"),
            Sender = Party(json, "sender"),
            Buyer = Party(json, "buyer"),
            Warehouse = Object(json, "warehouse") is { } warehouse && Long(warehouse, "id") is > 0 ? Warehouse(warehouse) : null,
            Packages = json.TryGetProperty("shipment_packages", out var packages) && packages.ValueKind == JsonValueKind.Array
                ? [.. packages.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object).Select(Package)]
                : [],
        };
    }

    public static (Shipment Shipment, IReadOnlyList<PriceOffer> Offers) Prices(JsonElement root)
    {
        if (!root.TryGetProperty("shipping_provider_with_price", out var list) || list.ValueKind != JsonValueKind.Array)
            throw Invalid();
        var offers = list.EnumerateArray().Select(item => PriceParser.Parse(
            Long(item, "id") ?? throw Invalid(),
            Text(item, "name") ?? throw Invalid(),
            Text(item, "price"))).ToArray();
        return (Shipment(Object(root, "shipment") ?? throw Invalid()), offers);
    }

    public static Warehouse Warehouse(JsonElement json) => new()
    {
        Id = Long(json, "id") is { } id and > 0 ? id : throw Invalid(),
        Name = Text(json, "name") ?? $"Depo {Text(json, "id")}",
        IsMain = Flag(json, "is_main"),
        ContactName = Text(json, "contact_name"),
        ContactPhone = Text(json, "contact_phone") ?? Text(json, "phone"),
        State = Text(json, "state"),
        City = Text(json, "city"),
        Address = Text(json, "address"),
        TaxNumber = Text(json, "tax_number"),
        TaxPlace = Text(json, "tax_place"),
    };

    public static Location Location(JsonElement json) =>
        new(Long(json, "id") is { } id and > 0 ? id : throw Invalid(), Text(json, "name") ?? throw Invalid());

    public static Webhook WebhookRoot(JsonElement root) => Webhook(Object(root, "data") ?? root);

    public static Webhook Webhook(JsonElement json) => new(
        Long(json, "id") is { } id and > 0 ? id : throw Invalid(),
        Text(json, "name") ?? string.Empty,
        Text(json, "url") ?? string.Empty,
        Text(json, "event_type") ?? string.Empty,
        Flag(json, "is_active"));

    public static decimal Credit(JsonElement root) =>
        Object(root, "data") is { } data && Number(data, "credit") is { } credit ? credit : throw Invalid();

    public static IEnumerable<JsonElement> Items(JsonElement root)
    {
        var array = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var data) ? data : root;
        return array.ValueKind == JsonValueKind.Array ? array.EnumerateArray() : throw Invalid();
    }

    public static AppException Invalid() => new(ErrorCodes.ApiInvalidResponse);

    private static Party? Party(JsonElement json, string prefix)
    {
        if (Object(json, prefix) is not { } party)
            return null;
        string? Field(string name) => Text(party, $"{prefix}_{name}");
        return new Party(Field("name"), Field("email"), Field("phone"), Field("phone2"), Field("tax_number"), Field("tax_place"), Field("address"), Field("state"), Field("city"));
    }

    private static ShipmentPackage Package(JsonElement json) =>
        new(Number(json, "desi"), Number(json, "real_desi"), Text(json, "barcode"), Text(json, "content"));

    private static decimal? Money(JsonElement json, JsonElement? pricing, string name) =>
        (pricing is { } detail ? Number(detail, name) : null) ?? Number(json, name);

    private static JsonElement? Object(JsonElement json, string name) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value : null;

    private static string? Text(JsonElement json, string name)
    {
        if (json.ValueKind != JsonValueKind.Object || !json.TryGetProperty(name, out var value))
            return null;
        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static long? Long(JsonElement json, string name) =>
        long.TryParse(Text(json, name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static int? Int(JsonElement json, string name) =>
        int.TryParse(Text(json, name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static decimal? Number(JsonElement json, string name) =>
        decimal.TryParse(Text(json, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static bool Flag(JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) && (value.ValueKind == JsonValueKind.True || Text(json, name) is "1" or "true");

    private static DateTimeOffset? Date(JsonElement json, string name)
    {
        var text = Text(json, name);
        if (text is null || !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var value))
            return null;
        if (value.Kind == DateTimeKind.Unspecified)
            return value.Year > 1 ? new DateTimeOffset(value, TurkeyOffset) : null;
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact) ? exact : null;
    }
}
