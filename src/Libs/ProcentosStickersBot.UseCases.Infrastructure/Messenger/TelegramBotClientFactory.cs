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

        return new TelegramBotClient(
            token: botToken,
            httpClient: HttpClientFactory.CreateWithoutRetries(webProxy));
    }
}
