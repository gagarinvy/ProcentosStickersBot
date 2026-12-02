namespace ProcentosStickersBot.UseCases.Infrastructure.Binance;

using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Ports;
using Serilog;

public static class BinanceQuoteSourceFactory
{
    public static IQuoteSource Create(
        HttpClientConfiguration httpClient,
        TimeZoneInfo timeZone,
        ILogger logger)
    {
        return new BinanceQuoteSource(
            client: HttpClientFactory.Create(
                configuration: httpClient,
                logger: logger),
            timeZone: timeZone);
    }
}
