namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;
using Serilog;

public static class RefreshStickerPacksFactory
{
    public static IRefreshStickerPacks Create(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        IRenderSticker renderSticker,
        IStickerSets stickerSets,
        TimeProvider timeProvider,
        ILogger logger)
    {
        return new RefreshStickerPacks(
            packs: packs,
            quoteSources: quoteSources,
            renderSticker: renderSticker,
            stickerSets: stickerSets,
            timeProvider: timeProvider,
            logger: logger);
    }
}
