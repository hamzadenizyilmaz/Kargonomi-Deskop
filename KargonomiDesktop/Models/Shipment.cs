
namespace KargonomiDesktop.Models;

public sealed record Shipment
{
    public required long Id { get; init; }
    public required string Status { get; init; }
    public required string StatusLabel { get; init; }
    public required StatusGroup StatusGroup { get; init; }
    public required ShipmentActions Actions { get; init; }
    public string? CarrierOrderId { get; init; }
    public string? CarrierBarcode { get; init; }
    public string? TrackingCode { get; init; }
    public string? CarrierName { get; init; }
    public string? OrderBarcode { get; init; }
    public string? EcommerceOrderNo { get; init; }
    public string? EcommerceProvider { get; init; }
    public int? PackageCount { get; init; }
    public decimal? EstimatedPrice { get; init; }
    public decimal? RealPrice { get; init; }
    public decimal? ExtraPrice { get; init; }
    public decimal? PriceDifference { get; init; }
    public string? BuyerName { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public DateTimeOffset? CarrierCreatedAt { get; init; }
    public DateTimeOffset? HandedOverAt { get; init; }
    public DateTimeOffset? DeliveredAt { get; init; }
    public Party? Sender { get; init; }
    public Party? Buyer { get; init; }
    public Warehouse? Warehouse { get; init; }
    public IReadOnlyList<ShipmentPackage> Packages { get; init; } = [];

    public decimal? TotalDesi =>
        Packages.Count > 0 && Packages.All(package => package.Desi is not null) ? Packages.Sum(package => package.Desi) : null;
}

public sealed record Party(
    string? Name,
    string? Email,
    string? Phone,
    string? Phone2,
    string? TaxNumber,
    string? TaxPlace,
    string? Address,
    string? State,
    string? City);

public sealed record ShipmentPackage(decimal? Desi, decimal? RealDesi, string? Barcode, string? Content);

public sealed record ShipmentPage(IReadOnlyList<Shipment> Items, int Page, int LastPage, int PerPage, int Total);

public sealed record CancellationResult(long ShipmentId, string Message);
