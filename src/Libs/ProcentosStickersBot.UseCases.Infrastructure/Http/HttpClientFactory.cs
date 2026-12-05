namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

using System.Net;
using System.Security.Cryptography.X509Certificates;
using Serilog;

public static class HttpClientFactory
{
    public static HttpClient Create(
        HttpClientConfiguration configuration,
        ILogger logger)
    {
        // Один клиент на всё время жизни сервиса; PooledConnectionLifetime заставляет переоткрывать соединения и перечитывать DNS
        var innerHandler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = configuration.PooledConnectionLifetime,
        };

        return Create(
            configuration: configuration,
            innerHandler: innerHandler,
            logger: logger);
    }

    // Сертификат сервера выдан корнем, которого нет в системе: этому корню доверяет только этот клиент
    public static HttpClient CreateTrustingRoot(
        HttpClientConfiguration configuration,
        X509Certificate2 trustedRoot,
        ILogger logger)
    {
        var innerHandler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = configuration.PooledConnectionLifetime,
        };
        innerHandler.SslOptions.CertificateChainPolicy = new X509ChainPolicy
        {
            TrustMode = X509ChainTrustMode.CustomRootTrust,
            CustomTrustStore = { trustedRoot },
        };

        return Create(
            configuration: configuration,
            innerHandler: innerHandler,
            logger: logger);
    }

    // Без ретраев: запрос с загружаемым файлом нельзя отправить повторно тем же сообщением, ответ 429 повторяет сам Telegram.Bot
    public static HttpClient CreateWithoutRetries(
        IWebProxy? proxy)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            Proxy = proxy,
            UseProxy = proxy is not null,
        };

#pragma warning disable RS0030 // Одно из двух мест в сервисе, где HttpClient создаётся напрямую: см. BannedSymbols.txt
        return new HttpClient(handler);
#pragma warning restore RS0030
    }

    private static HttpClient Create(
        HttpClientConfiguration configuration,
        SocketsHttpHandler innerHandler,
        ILogger logger)
    {
        var resiliencePipeline = ResiliencePipelineFactory.Create(
            timeout: configuration.Timeout,
            retryCount: configuration.RetryCount,
            logger: logger);

#pragma warning disable RS0030 // Одно из двух мест в сервисе, где HttpClient создаётся напрямую: см. BannedSymbols.txt
        return new HttpClient(
            handler: new ResilienceRequestHandler(
                innerHandler: innerHandler,
                pipeline: resiliencePipeline))
        {
            BaseAddress = new Uri(configuration.BaseAddress),

            // Таймаут на попытку и ретраи задаёт ResiliencePipeline, таймаут клиента не должен срабатывать раньше
            Timeout = Timeout.InfiniteTimeSpan,
        };
#pragma warning restore RS0030
    }
}
