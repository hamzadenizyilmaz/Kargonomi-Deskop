using System.Globalization;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Validation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Services;

public sealed class WebhookService(IKargonomiApi api, KeyedGate gate)
{
    private static readonly WebhookInputValidator Validator = new();

    public Task<IReadOnlyList<Webhook>> ListAsync(CancellationToken cancellationToken) => api.ListWebhooksAsync(cancellationToken);

    public Task<Webhook> GetAsync(long id, CancellationToken cancellationToken) => api.GetWebhookAsync(id, cancellationToken);

    public async Task CreateAsync(WebhookInput input, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter("webhook:create");
        cancellationToken.ThrowIfCancellationRequested();
        await api.CreateWebhookAsync(Prepare(input), CancellationToken.None).ConfigureAwait(false);
    }

    public async Task UpdateAsync(long id, WebhookInput input, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(Key(id));
        cancellationToken.ThrowIfCancellationRequested();
        await api.UpdateWebhookAsync(id, Prepare(input), CancellationToken.None).ConfigureAwait(false);
    }

    public async Task DeleteAsync(long id, CancellationToken cancellationToken)
    {
        using var lease = gate.Enter(Key(id));
        cancellationToken.ThrowIfCancellationRequested();
        await api.DeleteWebhookAsync(id, CancellationToken.None).ConfigureAwait(false);
    }

    private static WebhookInput Prepare(WebhookInput input)
    {
        var normalized = Normalize.Webhook(input);
        Rules.Ensure(Validator, normalized);
        return normalized;
    }

    private static string Key(long id) => $"webhook:{id.ToString(CultureInfo.InvariantCulture)}";
}
