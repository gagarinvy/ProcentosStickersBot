namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

using System.Net;
using Microsoft.Extensions.Logging;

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
            // Таймаут на попытку и ретраи задаёт ResiliencePipeline, таймаут клиента не должен срабатывать раньше
            Timeout = Timeout.InfiniteTimeSpan,
        };
#pragma warning restore RS0030
    }

    // Без ретраев: запрос с загружаемым файлом нельзя отправить повторно, повторы делает вызывающий код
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
}
