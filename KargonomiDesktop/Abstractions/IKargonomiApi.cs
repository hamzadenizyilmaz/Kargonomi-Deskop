using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Abstractions;

public interface IKargonomiApi
{
    Task<decimal> GetCreditAsync(CancellationToken cancellationToken);

    Task<decimal> GetCreditAsync(string candidateKey, CancellationToken cancellationToken);

    Task<ShipmentPage> ListShipmentsAsync(int page, CancellationToken cancellationToken);
    Task<Shipment> GetShipmentAsync(long id, CancellationToken cancellationToken);
    Task<Shipment> CreateShipmentAsync(ShipmentInput input, CancellationToken cancellationToken);
    Task ReplaceShipmentAsync(long id, ShipmentInput input, CancellationToken cancellationToken);
    Task PatchShipmentAsync(long id, PartyInput changedBuyerFields, CancellationToken cancellationToken);
    Task DeleteShipmentAsync(long id, CancellationToken cancellationToken);
    Task<CancellationResult> CancelShipmentAsync(long id, CancellationToken cancellationToken);
    Task<(Shipment Shipment, IReadOnlyList<PriceOffer> Offers)> ComparePricesAsync(long shipmentId, CancellationToken cancellationToken);
    Task<Shipment> ConfirmPriceAsync(long shipmentId, long carrierId, CancellationToken cancellationToken);
    Task<byte[]> GetBarcodePdfAsync(long shipmentId, BarcodeOptions options, CancellationToken cancellationToken);
    Task<IReadOnlyList<Warehouse>> ListWarehousesAsync(CancellationToken cancellationToken);
    Task CreateWarehouseAsync(WarehouseInput input, CancellationToken cancellationToken);
    Task<IReadOnlyList<Location>> ListStatesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Location>> ListCitiesAsync(long stateId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Webhook>> ListWebhooksAsync(CancellationToken cancellationToken);
    Task<Webhook> GetWebhookAsync(long id, CancellationToken cancellationToken);
    Task CreateWebhookAsync(WebhookInput input, CancellationToken cancellationToken);
    Task UpdateWebhookAsync(long id, WebhookInput input, CancellationToken cancellationToken);
    Task DeleteWebhookAsync(long id, CancellationToken cancellationToken);
}
