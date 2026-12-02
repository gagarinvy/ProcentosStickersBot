namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using Microsoft.Extensions.Logging;
using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;

public static class TelegramStickerSetsFactory
{
    public static IStickerSets Create(
        ITelegramBotClient client,
        TelegramBotIdentity identity,
        long ownerUserId,
        ILogger<TelegramStickerSets> logger)
    {
        return new TelegramStickerSets(
            client: client,
            identity: identity,
            ownerUserId: ownerUserId,
            logger: logger);
    }
}
