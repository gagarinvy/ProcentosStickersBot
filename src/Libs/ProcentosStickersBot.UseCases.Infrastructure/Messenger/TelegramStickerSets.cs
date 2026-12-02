namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

using Microsoft.Extensions.Logging;
using ProcentosStickersBot.UseCases.Ports;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

public sealed class TelegramStickerSets : IStickerSets
{
    private const int MaxAddAttempts = 10;

    private readonly ITelegramBotClient client;
    private readonly TelegramBotIdentity identity;
    private readonly long ownerUserId;
    private readonly ILogger<TelegramStickerSets> logger;

    public TelegramStickerSets(
        ITelegramBotClient client,
        TelegramBotIdentity identity,
        long ownerUserId,
        ILogger<TelegramStickerSets> logger)
    {
        this.client = client;
        this.identity = identity;
        this.ownerUserId = ownerUserId;
        this.logger = logger;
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

    public async Task DeleteStickerAsync(
        string stickerId,
        CancellationToken cancellationToken)
    {
        await this.client.DeleteStickerFromSet(
            sticker: new InputFileId(stickerId),
            cancellationToken: cancellationToken);
    }

    public async Task AddStickerAsync(
        string setName,
        byte[] png,
        string emoji,
        CancellationToken cancellationToken)
    {
        var name = await this.identity.GetStickerSetNameAsync(setName, cancellationToken);

        var attempt = 1;
        while (true)
        {
            try
            {
                using var stream = new MemoryStream(png);
                await this.client.AddStickerToSet(
                    userId: this.ownerUserId,
                    name: name,
                    sticker: new InputSticker(InputFile.FromStream(stream, "sticker.png"), StickerFormat.Static, [emoji]),
                    cancellationToken: cancellationToken);

                return;
            }
            catch (RequestException ex) when (attempt < MaxAddAttempts)
            {
                this.logger.LogWarning(
                    ex,
                    "Attempt {Attempt} to add sticker to {SetName} failed",
                    attempt,
                    name);
                attempt++;
            }
        }
    }
}
