namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

public sealed class TelegramStickerSets : IStickerSets
{
    private readonly ITelegramBotClient client;
    private readonly TelegramBotIdentity identity;
    private readonly long ownerUserId;

    public TelegramStickerSets(
        ITelegramBotClient client,
        TelegramBotIdentity identity,
        long ownerUserId)
    {
        this.client = client;
        this.identity = identity;
        this.ownerUserId = ownerUserId;
    }

    public async Task<IReadOnlyList<string>> GetStickerIdsAsync(
        string setName,
        CancellationToken cancellationToken)
    {
        var stickerSet = await this.client.GetStickerSet(
            name: await this.identity.GetStickerSetNameAsync(setName, cancellationToken),
            cancellationToken: cancellationToken);

        return [.. stickerSet.Stickers.Select(sticker => sticker.FileId)];
    }

    public async Task AddStickerAsync(
        string setName,
        byte[] png,
        string emoji,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(png);

        await this.client.AddStickerToSet(
            userId: this.ownerUserId,
            name: await this.identity.GetStickerSetNameAsync(setName, cancellationToken),
            sticker: new InputSticker(InputFile.FromStream(stream, "sticker.png"), StickerFormat.Static, [emoji]),
            cancellationToken: cancellationToken);
    }

    public async Task ReplaceStickerAsync(
        string setName,
        string stickerId,
        byte[] png,
        string emoji,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(png);

        await this.client.ReplaceStickerInSet(
            userId: this.ownerUserId,
            name: await this.identity.GetStickerSetNameAsync(setName, cancellationToken),
            oldSticker: stickerId,
            sticker: new InputSticker(InputFile.FromStream(stream, "sticker.png"), StickerFormat.Static, [emoji]),
            cancellationToken: cancellationToken);
    }

    public async Task DeleteStickerAsync(
        string stickerId,
        CancellationToken cancellationToken)
    {
        await this.client.DeleteStickerFromSet(
            sticker: new InputFileId(stickerId),
            cancellationToken: cancellationToken);
    }
}
