namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public sealed class AnswerMessage : IAnswerMessage
{
    private const string StartCommand = "/start";

    private readonly IReadOnlyDictionary<string, StickerPack> packs;
    private readonly IChat chat;

    public AnswerMessage(
        IReadOnlyDictionary<string, StickerPack> packs,
        IChat chat)
    {
        this.packs = packs;
        this.chat = chat;
    }

    public async Task ExecuteAsync(
        long chatId,
        string text,
        CancellationToken cancellationToken)
    {
        if (text == StartCommand)
        {
            await this.chat.SendMenuAsync(
                chatId: chatId,
                text: "Выбери стикерпак из предложенных ниже!",
                buttons: [.. this.packs.Keys],
                cancellationToken: cancellationToken);

            return;
        }

        if (!this.packs.TryGetValue(text, out var pack))
        {
            return;
        }

        await this.chat.SendStickerAsync(
            chatId: chatId,
            stickerId: pack.MainStickerId,
            cancellationToken: cancellationToken);

        await this.chat.SendStickerSetLinkAsync(
            chatId: chatId,
            setName: pack.SetName,
            text: "А теперь тапни по этому сообщению ❤️",
            cancellationToken: cancellationToken);
    }
}
