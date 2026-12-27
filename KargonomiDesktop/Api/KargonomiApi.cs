using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Api;

public sealed class KargonomiApi(ApiTransport transport) : IKargonomiApi
{
    public const int MaximumPdfBytes = 25 * 1024 * 1024;

    public Task<decimal> GetCreditAsync(CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("account.credit", HttpMethod.Get, "/user/credit", "user/credit"), JsonMapping.Credit, cancellationToken);

    public Task<decimal> GetCreditAsync(string candidateKey, CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("account.credit", HttpMethod.Get, "/user/credit", "user/credit", CandidateKey: candidateKey), JsonMapping.Credit, cancellationToken);

    public Task<ShipmentPage> ListShipmentsAsync(int page, CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("shipments.list", HttpMethod.Get, "/shipments", $"shipments?page={Text(page)}"), JsonMapping.Page, cancellationToken);

    public Task<Shipment> GetShipmentAsync(long id, CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("shipments.get", HttpMethod.Get, "/shipments/{id}", $"shipments/{Text(id)}"), JsonMapping.ShipmentRoot, cancellationToken);

    public async Task<Shipment> CreateShipmentAsync(ShipmentInput input, CancellationToken cancellationToken)
    {
        var reply = await transport.SendAsync(Json("shipments.create", HttpMethod.Post, "/shipments", "shipments", new JsonObject { ["shipment"] = ShipmentBody(input, clearEmpty: false) }), cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonMapping.Read(reply.Body, JsonMapping.ShipmentRoot);
        }
        catch (AppException error)
        {
            // Kayıt oluşmuş olabilir, tekrar gönderilmez.
            throw new AppException(ErrorCodes.ApiOutcomeUnknown, error) { OutcomeUnknown = true };
        }
    }

    public Task ReplaceShipmentAsync(long id, ShipmentInput input, CancellationToken cancellationToken) =>
        transport.SendAsync(Json("shipments.replace", HttpMethod.Put, "/shipments/{id}", $"shipments/{Text(id)}", new JsonObject { ["shipment"] = ShipmentBody(input, clearEmpty: true) }), cancellationToken);

    public Task PatchShipmentAsync(long id, PartyInput changedBuyerFields, CancellationToken cancellationToken)
    {
        var body = new JsonObject();
        AddParty(body, "buyer", changedBuyerFields, clearEmpty: false);
        return transport.SendAsync(Json("shipments.patch", HttpMethod.Patch, "/shipments/{id}", $"shipments/{Text(id)}", new JsonObject { ["shipment"] = body }), cancellationToken);
    }

    public Task DeleteShipmentAsync(long id, CancellationToken cancellationToken) =>
        transport.SendAsync(new ApiCall("shipments.delete", HttpMethod.Delete, "/shipments/{id}", $"shipments/{Text(id)}"), cancellationToken);

    public async Task<CancellationResult> CancelShipmentAsync(long id, CancellationToken cancellationToken)
    {
        var reply = await transport.SendAsync(Json("shipments.cancel", HttpMethod.Post, "/shipments/cancel", "shipments/cancel", new JsonObject { ["shipment_id"] = id }), cancellationToken).ConfigureAwait(false);
        string? message = null;
        try
        {
            message = JsonMapping.Read(reply.Body, root => root.ValueKind == JsonValueKind.Object && root.TryGetProperty("message", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null);
        }
        catch (AppException)
        {
            // İptal kabul edildi, mesajı okunamadı.
            message = null;
        }

        return new CancellationResult(id, string.IsNullOrWhiteSpace(message) ? "İptal talebi alındı." : message);
    }

    public Task<(Shipment Shipment, IReadOnlyList<PriceOffer> Offers)> ComparePricesAsync(long shipmentId, CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("pricing.compare", HttpMethod.Get, "/shipment-price-comparison/{id}", $"shipment-price-comparison/{Text(shipmentId)}"), JsonMapping.Prices, cancellationToken);

    public async Task<Shipment> ConfirmPriceAsync(long shipmentId, long carrierId, CancellationToken cancellationToken)
    {
        var call = new ApiCall("pricing.confirm", HttpMethod.Post, "/confirm-shipping-price", "confirm-shipping-price", () => new MultipartFormDataContent
        {
            { new StringContent(Text(shipmentId)), "shipment_id" },
            { new StringContent(Text(carrierId)), "shipping_provider_id" },
        });
        var reply = await transport.SendAsync(call, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonMapping.Read(reply.Body, root => JsonMapping.Prices(root).Shipment);
        }
        catch (AppException error)
        {
            throw new AppException(ErrorCodes.ApiOutcomeUnknown, error) { OutcomeUnknown = true };
        }
    }

    public async Task<byte[]> GetBarcodePdfAsync(long shipmentId, BarcodeOptions options, CancellationToken cancellationToken)
    {
        var query = new StringBuilder("format=pdf");
        void Flag(string name, bool? value)
        {
            if (value is { } set)
                query.Append('&').Append(name).Append('=').Append(set ? '1' : '0');
        }

        Flag("packageContentVisibility", options.ShowContent);
        Flag("warningVisibility", options.ShowWarning);
        Flag("integratedOrderNoVisibility", options.ShowOrderNo);
        var reply = await transport.SendAsync(new ApiCall("barcode.get", HttpMethod.Get, "/shipments/{id}/barcode", $"shipments/{Text(shipmentId)}/barcode?{query}"), cancellationToken).ConfigureAwait(false);
        return BarcodeDecoder.Decode(reply.Body);
    }

    public Task<IReadOnlyList<Warehouse>> ListWarehousesAsync(CancellationToken cancellationToken) =>
        ReadListAsync(new ApiCall("warehouses.list", HttpMethod.Get, "/warehouses", "warehouses"), JsonMapping.Warehouse, cancellationToken);

    public Task CreateWarehouseAsync(WarehouseInput input, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["name"] = input.Name,
            ["is_main"] = input.IsMain,
            ["contact_name"] = input.ContactName,
            ["contact_phone"] = input.ContactPhone,
            ["address"] = input.Address,
            ["state_id"] = input.StateId,
            ["city_id"] = input.CityId,
        };
        if (input.TaxNumber is not null)
            body["tax_number"] = input.TaxNumber;
        return transport.SendAsync(Json("warehouses.create", HttpMethod.Post, "/warehouses", "warehouses", new JsonObject { ["warehouse"] = body }), cancellationToken);
    }

    public Task<IReadOnlyList<Location>> ListStatesAsync(CancellationToken cancellationToken) =>
        ReadListAsync(new ApiCall("locations.states", HttpMethod.Get, "/states", "states"), JsonMapping.Location, cancellationToken);

    public Task<IReadOnlyList<Location>> ListCitiesAsync(long stateId, CancellationToken cancellationToken) =>
        ReadListAsync(new ApiCall("locations.cities", HttpMethod.Get, "/cities/{stateId}", $"cities/{Text(stateId)}"), JsonMapping.Location, cancellationToken);

    public Task<IReadOnlyList<Webhook>> ListWebhooksAsync(CancellationToken cancellationToken) =>
        ReadListAsync(new ApiCall("webhooks.list", HttpMethod.Get, "/webhooks", "webhooks"), JsonMapping.Webhook, cancellationToken);

    public Task<Webhook> GetWebhookAsync(long id, CancellationToken cancellationToken) =>
        ReadAsync(new ApiCall("webhooks.get", HttpMethod.Get, "/webhooks/{id}", $"webhooks/{Text(id)}"), JsonMapping.WebhookRoot, cancellationToken);

    public Task CreateWebhookAsync(WebhookInput input, CancellationToken cancellationToken) =>
        transport.SendAsync(Json("webhooks.create", HttpMethod.Post, "/webhooks", "webhooks", WebhookBody(input)), cancellationToken);

    public Task UpdateWebhookAsync(long id, WebhookInput input, CancellationToken cancellationToken) =>
        transport.SendAsync(Json("webhooks.update", HttpMethod.Put, "/webhooks/{id}", $"webhooks/{Text(id)}", WebhookBody(input)), cancellationToken);

    public Task DeleteWebhookAsync(long id, CancellationToken cancellationToken) =>
        transport.SendAsync(new ApiCall("webhooks.delete", HttpMethod.Delete, "/webhooks/{id}", $"webhooks/{Text(id)}"), cancellationToken);

    private async Task<T> ReadAsync<T>(ApiCall call, Func<JsonElement, T> map, CancellationToken cancellationToken) =>
        JsonMapping.Read((await transport.SendAsync(call, cancellationToken).ConfigureAwait(false)).Body, map);

    private Task<IReadOnlyList<T>> ReadListAsync<T>(ApiCall call, Func<JsonElement, T> map, CancellationToken cancellationToken) =>
        ReadAsync<IReadOnlyList<T>>(call, root => [.. JsonMapping.Items(root).Select(map)], cancellationToken);

    private static ApiCall Json(string operation, HttpMethod method, string route, string path, JsonObject body) =>
        new(operation, method, route, path, () => JsonContent.Create(body));

    private static JsonObject ShipmentBody(ShipmentInput input, bool clearEmpty)
    {
        var body = new JsonObject();
        if (input.WarehouseId is { } warehouseId)
            body["warehouse_id"] = warehouseId;
        else
            AddParty(body, "sender", input.Sender ?? new PartyInput(), clearEmpty);
        AddParty(body, "buyer", input.Buyer ?? new PartyInput(), clearEmpty);
        body["packages"] = new JsonArray([.. (input.Packages ?? []).Select(package => new JsonObject
        {
            ["content"] = package.Content ?? string.Empty,
            ["barcode"] = package.Barcode ?? string.Empty,
            ["desi"] = package.Desi,
        })]);
        return body;
    }

    private static void AddParty(JsonObject body, string prefix, PartyInput party, bool clearEmpty)
    {
        void Add(string name, string? value)
        {
            if (value is not null || clearEmpty)
                body[$"{prefix}_{name}"] = value ?? string.Empty;
        }

        Add("name", party.Name);
        Add("email", party.Email);
        Add("tax_number", party.TaxNumber);
        Add("tax_place", party.TaxPlace);
        Add("phone", party.Phone);
        Add("address", party.Address);
        if (party.StateId is { } stateId)
            body[$"{prefix}_state_id"] = stateId;
        if (party.CityId is { } cityId)
            body[$"{prefix}_city_id"] = cityId;
    }

    private static JsonObject WebhookBody(WebhookInput input) => new()
    {
        ["name"] = input.Name,
        ["url"] = input.Url,
        ["event_type"] = input.EventType,
        ["is_active"] = input.IsActive,
    };

    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);
}

internal static class BarcodeDecoder
{
    private const string DataUri = "data:application/pdf;base64,";

    public static byte[] Decode(byte[] body)
    {
        if (IsPdf(body))
            return body;
        var text = FindText(body)?.Trim();
        if (string.IsNullOrEmpty(text))
            throw new AppException(ErrorCodes.BarcodeInvalid);
        if (text.StartsWith(DataUri, StringComparison.OrdinalIgnoreCase))
            text = text[DataUri.Length..];
        try
        {
            var pdf = Convert.FromBase64String(text);
            return IsPdf(pdf) ? pdf : throw new AppException(ErrorCodes.BarcodeInvalid);
        }
        catch (FormatException error)
        {
            throw new AppException(ErrorCodes.BarcodeInvalid, error);
        }
    }

    private static string? FindText(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var value = document.RootElement;
            for (var depth = 0; depth < 2 && value.ValueKind == JsonValueKind.Object; depth++)
            {
                if (value.TryGetProperty("data", out var data) || value.TryGetProperty("barcode", out data))
                    value = data;
            }

            return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        catch (JsonException)
        {
            return Encoding.ASCII.GetString(body);
        }
    }

    private static bool IsPdf(byte[] bytes) =>
        bytes.Length is > 32 and <= KargonomiApi.MaximumPdfBytes
        && bytes.AsSpan().StartsWith("%PDF-"u8)
        && bytes.AsSpan(Math.Max(0, bytes.Length - 1024)).IndexOf("%%EOF"u8) >= 0;
}
