namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;

public sealed record StickerCard(
    Company Company,
    IReadOnlyList<PricePoint> History,
    double Percent,
    Trend Trend)
{
    public static StickerCard Create(
        Company company,
        IReadOnlyList<PricePoint> history)
    {
        var yearAgoPrice = history[0].Price;
        var percent = (history[^1].Price - yearAgoPrice) / yearAgoPrice * 100.0;

        return new StickerCard(
            Company: company,
            History: history,
            Percent: percent,
            Trend: percent < 0 ? Trend.Falling : Trend.Rising);
    }
}
