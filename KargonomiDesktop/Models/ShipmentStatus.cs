namespace KargonomiDesktop.Models;

public enum StatusGroup
{
    Draft,
    Active,
    Delivered,
    Problem,
    Cancelled,
    Unknown,
}

public sealed record StatusInfo(string Code, string Label, StatusGroup Group);

public static class ShipmentStatus
{
    public const string Draft = "draft";
    public const string Ready = "ready";
    public const string OrderFailed = "webservice_order_failed";
    public const string OrderCreating = "webservice_order_creating";
    public const string OrderCreated = "webservice_order_created";
    public const string Checking = "webservice_checking_shipment";
    public const string Started = "webservice_shipment_started";
    public const string Delivered = "webservice_shipment_delivered";
    public const string NotDelivered = "webservice_shipment_not_delivered";
    public const string Returning = "webservice_shipment_returning";
    public const string Missing = "webservice_shipment_missing";
    public const string Cancelled = "cancelled";
    public const string CancellationRequested = "request_for_cancellation";

    public static IReadOnlyList<StatusInfo> All { get; } =
    [
        new(Draft, "Taslak", StatusGroup.Draft),
        new(Ready, "İşleme Hazır", StatusGroup.Active),
        new(OrderFailed, "Kargo Sipariş Oluşturulamadı", StatusGroup.Problem),
        new(OrderCreating, "Kargo Siparişi Oluşturuluyor", StatusGroup.Active),
        new(OrderCreated, "Kargo Siparişi Oluşturuldu", StatusGroup.Active),
        new(Checking, "Kargo Kaydı Kontrol Ediliyor", StatusGroup.Active),
        new(Started, "Kargo Teslim Sürecinde", StatusGroup.Active),
        new(Delivered, "Kargo Teslim Edildi", StatusGroup.Delivered),
        new(NotDelivered, "Kargo Teslim Edilemedi", StatusGroup.Problem),
        new(Returning, "Kargo Geri Geliyor", StatusGroup.Problem),
        new(Missing, "Kargo Kayıp", StatusGroup.Problem),
        new(Cancelled, "Kargo İptal Edildi", StatusGroup.Cancelled),
        new(CancellationRequested, "İptal Talebi Alındı", StatusGroup.Cancelled),
    ];

    private static readonly Dictionary<string, StatusInfo> ByCode = All.ToDictionary(item => item.Code, StringComparer.Ordinal);

    public static StatusInfo Resolve(string? code, string? apiLabel)
    {
        if (code is not null && ByCode.TryGetValue(code, out var known))
            return known;
        var label = string.IsNullOrWhiteSpace(apiLabel) ? (string.IsNullOrWhiteSpace(code) ? "Bilinmiyor" : code) : apiLabel;
        return new StatusInfo(code ?? string.Empty, label, StatusGroup.Unknown);
    }
}

public sealed record ShipmentActions(bool Edit, bool Delete, bool Price, bool Cancel, bool Barcode)
{
    public static ShipmentActions For(string? status)
    {
        // Bilinmeyen durumda işlem yapılmaz.
        var open = status is ShipmentStatus.Draft or ShipmentStatus.Ready or ShipmentStatus.Checking
            or ShipmentStatus.OrderCreating or ShipmentStatus.OrderCreated or ShipmentStatus.OrderFailed;
        return new ShipmentActions(
            Edit: open,
            Delete: open,
            Price: open,
            Cancel: status is ShipmentStatus.Ready,
            Barcode: status is not (ShipmentStatus.Draft or ShipmentStatus.Cancelled));
    }
}
