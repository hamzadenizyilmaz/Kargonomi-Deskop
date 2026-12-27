using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Validation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Services;

public sealed class AccountService(
    IKargonomiApi api,
    ICredentialVault vault,
    ISettingsStore settings,
    IDesktopShell shell,
    ShipmentSnapshot snapshot,
    BarcodeService barcodes,
    IOperationJournal journal,
    IDraftStore drafts,
    TimeProvider time)
{
    private static readonly AppSettingsValidator SettingsValidator = new();

    public async Task<CredentialView> PromptKeyAsync(CancellationToken cancellationToken)
    {
        var changed = await shell.PromptApiKeyAsync(
            async (candidate, token) =>
            {
                var key = candidate.Trim();
                if (key.Length == 0)
                    throw new AppException(ErrorCodes.ApiKeyMissing);
                if (key.Length > 4096 || key.Any(c => c is < '!' or > '~'))
                    throw new AppException(ErrorCodes.ApiKeyInvalid);
                await api.GetCreditAsync(key, token).ConfigureAwait(false);
                vault.Store(key);
                ForgetAccountData();
            },
            cancellationToken).ConfigureAwait(false);
        return new CredentialView(vault.State, changed);
    }

    public async Task<CredentialView> RemoveKeyAsync(CancellationToken cancellationToken)
    {
        vault.Clear();
        ForgetAccountData();
        await drafts.ClearAsync(cancellationToken).ConfigureAwait(false);
        foreach (var entry in await journal.ListOpenAsync(cancellationToken).ConfigureAwait(false))
            await journal.RemoveAsync(entry.ClientKey, cancellationToken).ConfigureAwait(false);
        await settings.SaveAsync(settings.Current with { DefaultWarehouseId = null }, cancellationToken).ConfigureAwait(false);
        return new CredentialView(vault.State, true);
    }

    public async Task<ConnectionView> TestAsync(CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        try
        {
            await api.GetCreditAsync(cancellationToken).ConfigureAwait(false);
            return new ConnectionView(true, null, null, (int)time.GetElapsedTime(started).TotalMilliseconds, time.GetUtcNow());
        }
        catch (AppException error)
        {
            return new ConnectionView(false, error.Code, error.Message, null, time.GetUtcNow());
        }
    }

    public async Task<CreditView> CreditAsync(CancellationToken cancellationToken) =>
        new(await api.GetCreditAsync(cancellationToken).ConfigureAwait(false), time.GetUtcNow());

    public async Task<AppSettings> SaveSettingsAsync(AppSettings value, CancellationToken cancellationToken)
    {
        Rules.Ensure(SettingsValidator, value, ErrorCodes.ConfigSaveFailed);
        await settings.SaveAsync(value, cancellationToken).ConfigureAwait(false);
        shell.ApplyTheme(value.Theme);
        return settings.Current;
    }

    private void ForgetAccountData()
    {
        snapshot.Clear();
        barcodes.Clear();
    }
}
