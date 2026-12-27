using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Services;

public sealed class PricingService(IKargonomiApi api, ShipmentService shipments, KeyedGate gate, TimeProvider time)
{
    public async Task<PriceView> CompareAsync(long shipmentId, CancellationToken cancellationToken)
    {
        // Fiyat yanıtında depo yok.
        var shipment = await shipments.RequireAsync(shipmentId, actions => actions.Price, cancellationToken).ConfigureAwait(false);
        var (_, raw) = await api.ComparePricesAsync(shipmentId, cancellationToken).ConfigureAwait(false);
        var offers = PriceParser.Rank(raw);
        var mixedVat = offers.Where(offer => offer.State == OfferState.Priced).Select(offer => offer.Vat).Distinct().Count() > 1;
        return new PriceView(shipment, offers, mixedVat, time.GetUtcNow());
    }

    public async Task<Shipment> ConfirmAsync(ConfirmPriceRequest request, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(ShipmentService.Key(request.ShipmentId));
        var view = await CompareAsync(request.ShipmentId, cancellationToken).ConfigureAwait(false);
        var offer = view.Offers.FirstOrDefault(item => item.CarrierId == request.CarrierId);
        if (offer is null || offer.State is OfferState.OutOfService or OfferState.Unavailable)
            throw new AppException(ErrorCodes.NoValidPrice);
        if (offer.State == OfferState.Priced && offer.RawPrice != request.ExpectedRawPrice)
            throw new AppException(ErrorCodes.PriceChanged);

        await api.ConfirmPriceAsync(request.ShipmentId, request.CarrierId, CancellationToken.None).ConfigureAwait(false);
        return await shipments.GetAsync(request.ShipmentId, cancellationToken).ConfigureAwait(false);
    }
}
