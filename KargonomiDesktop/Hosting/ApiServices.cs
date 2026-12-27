using System.Net;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Api;
using Microsoft.Extensions.DependencyInjection;

namespace KargonomiDesktop.Hosting;

public static class ApiServices
{
    public static IServiceCollection AddKargonomiApi(this IServiceCollection services)
    {
        services.AddHttpClient(ApiTransport.ClientName, client =>
            {
                // Süreyi ApiTransport sınırlar.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.MaxResponseContentBufferSize = ApiTransport.MaximumResponseBytes;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // Anahtar başka sunucuya gitmesin.
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
                ConnectTimeout = TimeSpan.FromSeconds(15),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 6,
            })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
            .RemoveAllLoggers();
        services.AddSingleton<ApiTransport>();
        services.AddSingleton<IKargonomiApi, KargonomiApi>();
        return services;
    }
}
