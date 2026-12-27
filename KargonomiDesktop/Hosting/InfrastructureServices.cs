using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Services;
using KargonomiDesktop.Logging;
using KargonomiDesktop.Printing;
using KargonomiDesktop.Security;
using KargonomiDesktop.Storage;
using KargonomiDesktop.Updates;
using Microsoft.Extensions.DependencyInjection;

namespace KargonomiDesktop.Hosting;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<ICredentialVault, CredentialVault>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton<ISettingsStore>(provider => provider.GetRequiredService<SettingsStore>());
        services.AddSingleton<LocalStore>();
        services.AddSingleton<IOperationJournal>(provider => provider.GetRequiredService<LocalStore>());
        services.AddSingleton<IDraftStore>(provider => provider.GetRequiredService<LocalStore>());
        services.AddSingleton<ILocationCache>(provider => provider.GetRequiredService<LocalStore>());
        services.AddSingleton<IFileWriter, FileWriter>();
        services.AddSingleton<IPdfRenderer, PdfRenderer>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<LogStore>();
        services.AddSingleton<ILogStore>(provider => provider.GetRequiredService<LogStore>());
        services.AddSingleton<IRequestMonitor, RequestMonitor>();
        services.AddSingleton<INetworkStatus, NetworkStatus>();
        services.AddHttpClient(UpdateService.ClientName, client => client.Timeout = TimeSpan.FromMinutes(15))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(15) })
            .RemoveAllLoggers();
        services.AddSingleton<IUpdateService, UpdateService>();
        return services;
    }
}
