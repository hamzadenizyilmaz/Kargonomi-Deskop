using System.IO;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Bridge;
using KargonomiDesktop.Services;
using KargonomiDesktop.Shell;
using KargonomiDesktop.Storage;
using KargonomiDesktop.Logging;
using KargonomiDesktop.Updates;
using KargonomiDesktop.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace KargonomiDesktop.Hosting;

internal static class Composition
{
    public static ServiceProvider Build(AppPaths paths)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();
        var runtime = new RuntimeInfo();

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.ClearProviders().SetMinimumLevel(LogLevel.Information).AddSerilog(LogStore.Create(paths, runtime.AppVersion), dispose: true));
        services.AddSingleton(paths);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRuntimeInfo>(runtime);
        services.Configure<UpdateOptions>(configuration.GetSection(UpdateOptions.SectionName));
        services.AddInfrastructure();
        services.AddKargonomiApi();

        services.AddSingleton<KeyedGate>();
        services.AddSingleton<ShipmentSnapshot>();
        services.AddSingleton<LocationService>();
        services.AddSingleton<ShipmentService>();
        services.AddSingleton<PricingService>();
        services.AddSingleton<BarcodeService>();
        services.AddSingleton<WarehouseService>();
        services.AddSingleton<WebhookService>();
        services.AddSingleton<AccountService>();
        services.AddSingleton<ExportService>();
        services.AddSingleton<DiagnosticsService>();
        services.AddSingleton<BridgeOperations>();
        services.AddSingleton(provider =>
        {
            var router = new BridgeRouter(provider.GetRequiredService<ILogger<BridgeRouter>>());
            provider.GetRequiredService<BridgeOperations>().Register(router);
            return router;
        });

        services.AddSingleton<DesktopShell>();
        services.AddSingleton<IDesktopShell>(provider => provider.GetRequiredService<DesktopShell>());
        services.AddSingleton<EventPublisher>();
        services.AddSingleton<IEventPublisher>(provider => provider.GetRequiredService<EventPublisher>());
        services.AddSingleton<MainWindow>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
