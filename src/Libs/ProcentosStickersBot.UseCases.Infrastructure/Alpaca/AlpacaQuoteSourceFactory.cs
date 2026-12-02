namespace ProcentosStickersBot.UseCases.Infrastructure.Alpaca;

using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Ports;
using Serilog;

public static class AlpacaQuoteSourceFactory
{
    public static IQuoteSource Create(
        string keyId,
        string secretKey,
        HttpClientConfiguration httpClient,
        TimeZoneInfo timeZone,
        ILogger logger)
    {
        var client = HttpClientFactory.Create(
            configuration: httpClient,
            logger: logger);

        client.DefaultRequestHeaders.Add("APCA-API-KEY-ID", keyId);
        client.DefaultRequestHeaders.Add("APCA-API-SECRET-KEY", secretKey);

        return new AlpacaQuoteSource(
            client: client,
            timeZone: timeZone);
    }
}
