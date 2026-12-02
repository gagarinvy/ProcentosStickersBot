namespace ProcentosStickersBot.UseCases.Infrastructure.Quotes;

using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Ports;

public static class JsonPathQuoteSourceFactory
{
    public static IQuoteSource Create(
        QuoteApiConfiguration configuration,
        TimeZoneInfo timeZone,
        ILogger<JsonPathQuoteSource> logger)
    {
        var client = HttpClientFactory.Create(
            configuration: configuration.HttpClient,
            logger: logger);

        if (!string.IsNullOrEmpty(configuration.Username))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                scheme: "Basic",
                parameter: Convert.ToBase64String(Encoding.ASCII.GetBytes($"{configuration.Username}:{configuration.Password}")));
        }

        return new JsonPathQuoteSource(
            client: client,
            configuration: configuration,
            timeZone: timeZone);
    }
}
