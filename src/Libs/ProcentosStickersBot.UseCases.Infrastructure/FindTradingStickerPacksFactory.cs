namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public static class FindTradingStickerPacksFactory
{
    public static IFindTradingStickerPacks Create(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        TimeProvider timeProvider)
    {
        return new FindTradingStickerPacks(
            packs: packs,
            quoteSources: quoteSources,
            timeProvider: timeProvider);
    }
}
