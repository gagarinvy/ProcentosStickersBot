namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using Telegram.Bot;

public sealed class TelegramBotIdentity
{
    private readonly ITelegramBotClient client;
    private string? username;

    public TelegramBotIdentity(
        ITelegramBotClient client)
    {
        this.client = client;
    }

    // Telegram требует, чтобы имя набора стикеров бота заканчивалось на _by_<имя бота>
    public async Task<string> GetStickerSetNameAsync(
        string setName,
        CancellationToken cancellationToken)
    {
        if (this.username is null)
        {
            var me = await this.client.GetMe(cancellationToken);
            this.username = me.Username.FailIfNull();
        }

        return $"{setName}_by_{this.username}";
    }
}
