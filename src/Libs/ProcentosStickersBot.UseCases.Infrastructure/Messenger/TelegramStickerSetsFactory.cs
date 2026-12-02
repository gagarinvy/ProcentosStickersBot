namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;

public static class TelegramStickerSetsFactory
{
    public static IStickerSets Create(
        ITelegramBotClient client,
        TelegramBotIdentity identity,
        long ownerUserId)
    {
        return new TelegramStickerSets(
            client: client,
            identity: identity,
            ownerUserId: ownerUserId);
    }
}
