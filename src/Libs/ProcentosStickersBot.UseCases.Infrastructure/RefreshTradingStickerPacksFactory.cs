namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;

public static class RefreshTradingStickerPacksFactory
{
    public static IRefreshTradingStickerPacks Create(
        IFindTradingStickerPacks findTradingStickerPacks,
        IRefreshStickerPacks refreshStickerPacks,
        MarketSchedule schedule,
        TimeProvider timeProvider)
    {
        return new RefreshTradingStickerPacks(
            findTradingStickerPacks: findTradingStickerPacks,
            refreshStickerPacks: refreshStickerPacks,
            schedule: schedule,
            timeProvider: timeProvider);
    }
}
