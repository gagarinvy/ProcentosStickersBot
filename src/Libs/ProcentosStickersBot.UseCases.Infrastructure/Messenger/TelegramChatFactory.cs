namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;

public static class TelegramChatFactory
{
    public static IChat Create(
        ITelegramBotClient client,
        TelegramBotIdentity identity)
    {
        return new TelegramChat(
            client: client,
            identity: identity);
    }
}
