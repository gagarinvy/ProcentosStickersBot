namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

public sealed class TelegramChat : IChat
{
    private readonly ITelegramBotClient client;
    private readonly TelegramBotIdentity identity;

    public TelegramChat(
        ITelegramBotClient client,
        TelegramBotIdentity identity)
    {
        this.client = client;
        this.identity = identity;
    }

    public async Task SendMenuAsync(
        long chatId,
        string text,
        IReadOnlyList<string> buttons,
        CancellationToken cancellationToken)
    {
        await this.client.SendMessage(
            chatId: chatId,
            text: text,
            replyMarkup: new ReplyKeyboardMarkup(buttons.Select(button => new KeyboardButton(button)))
            {
                ResizeKeyboard = true,
            },
            cancellationToken: cancellationToken);
    }

    public async Task SendStickerAsync(
        long chatId,
        string stickerId,
        CancellationToken cancellationToken)
    {
        await this.client.SendSticker(
            chatId: chatId,
            sticker: new InputFileId(stickerId),
            cancellationToken: cancellationToken);
    }

    public async Task SendStickerSetLinkAsync(
        long chatId,
        string setName,
        string text,
        CancellationToken cancellationToken)
    {
        var name = await this.identity.GetStickerSetNameAsync(setName, cancellationToken);

        await this.client.SendMessage(
            chatId: chatId,
            text: $"<a href=\"https://t.me/addstickers/{name}\">{text}</a>",
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);
    }

    public async Task SendTextAsync(
        string chatId,
        string text,
        CancellationToken cancellationToken)
    {
        await this.client.SendMessage(
            chatId: new ChatId(chatId),
            text: text,
            cancellationToken: cancellationToken);
    }
}
