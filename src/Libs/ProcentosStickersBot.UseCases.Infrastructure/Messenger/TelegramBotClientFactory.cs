namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using System.Net;
using ProcentosStickersBot.UseCases.Infrastructure.Http;
using Telegram.Bot;

public static class TelegramBotClientFactory
{
    public static ITelegramBotClient Create(
        string botToken,
        TelegramProxyConfiguration proxy)
    {
        var webProxy = proxy.UseProxy
            ? new WebProxy($"socks5://{proxy.Host}:{proxy.Port}")
            {
                Credentials = new NetworkCredential(proxy.UserName, proxy.Password),
            }
            : null;

        // Ответ 429 "retry after N" клиент повторяет сам, дождавшись N секунд, если N не больше RetryThreshold
        var options = new TelegramBotClientOptions(botToken)
        {
            RetryThreshold = 60,
            RetryCount = 3,
        };

        return new TelegramBotClient(
            options: options,
            httpClient: HttpClientFactory.CreateWithoutRetries(webProxy));
    }
}
