namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public static class RefreshTradingStickerPacksFactory
{
    public static IRefreshTradingStickerPacks Create(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        IRefreshStickerPacks refreshStickerPacks,
        MarketSchedule schedule,
        TimeProvider timeProvider)
    {
        return new RefreshTradingStickerPacks(
            packs: packs,
            quoteSources: quoteSources,
            refreshStickerPacks: refreshStickerPacks,
            schedule: schedule,
            timeProvider: timeProvider);
    }
}
