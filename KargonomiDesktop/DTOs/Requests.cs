namespace KargonomiDesktop.DTOs;

public sealed record IdRequest(long Id);

public sealed record PartyInput
{
    public string? Name { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? TaxNumber { get; init; }
    public string? TaxPlace { get; init; }
    public string? Address { get; init; }
    public long? StateId { get; init; }
    public long? CityId { get; init; }
}

public sealed record PackageInput
{
    public string? Desi { get; init; }
    public string? Content { get; init; }
    public string? Barcode { get; init; }
}

public sealed record ShipmentInput
{
    public long? WarehouseId { get; init; }
    public PartyInput? Sender { get; init; }
    public PartyInput? Buyer { get; init; }
    public IReadOnlyList<PackageInput>? Packages { get; init; }
}

public sealed record CreateShipmentRequest(string ClientKey, ShipmentInput Shipment);

public sealed record UpdateShipmentRequest(long Id, ShipmentInput Shipment);

public enum QueryScope
{
    Page,

    All,
}

public enum ShipmentSort
{
    Created,
    Id,
    Buyer,
    Status,
    Carrier,
    Price,
}

public sealed record ShipmentQuery
{
    public QueryScope Scope { get; init; }
    public int Page { get; init; } = 1;
    public string? Search { get; init; }
    public string? Status { get; init; }
    public string? Carrier { get; init; }
    public long? WarehouseId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public ShipmentSort Sort { get; init; } = ShipmentSort.Created;
    public bool Descending { get; init; } = true;
}

public enum ExportFormat
{
    Csv,
    Xlsx,
}

public sealed record ExportRequest(ExportFormat Format, ShipmentQuery Query);

public sealed record ConfirmPriceRequest(long ShipmentId, long CarrierId, string? ExpectedRawPrice);

public sealed record BarcodeOptions
{
    public bool? ShowContent { get; init; }
    public bool? ShowWarning { get; init; }
    public bool? ShowOrderNo { get; init; }
}

public sealed record BarcodeRequest(long ShipmentId, BarcodeOptions? Options);

public sealed record DocumentRequest(string DocumentId);

public sealed record PrintRequest(IReadOnlyList<long> ShipmentIds, string? Printer, int Copies, BarcodeOptions? Options);

public sealed record WarehouseInput
{
    public string? Name { get; init; }
    public bool IsMain { get; init; }
    public string? ContactName { get; init; }
    public string? ContactPhone { get; init; }
    public string? Address { get; init; }
    public long? StateId { get; init; }
    public long? CityId { get; init; }
    public string? TaxNumber { get; init; }
}

public sealed record StatesRequest(bool Refresh);

public sealed record CitiesRequest(long StateId, bool Refresh);

public sealed record WebhookInput
{
    public string? Name { get; init; }
    public string? Url { get; init; }
    public string? EventType { get; init; }
    public bool IsActive { get; init; }
}

public sealed record UpdateWebhookRequest(long Id, WebhookInput Webhook);

public sealed record PendingRequest(string ClientKey);

public sealed record DraftInput(string ClientKey, ShipmentInput Shipment);

public sealed record UrlRequest(string Url);

public sealed record TextRequest(string Text);

public sealed record FrontendErrorRequest(string Code, string Name, string? Location);
