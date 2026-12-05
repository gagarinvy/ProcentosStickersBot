namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public sealed class RefreshTradingStickerPacks : IRefreshTradingStickerPacks
{
    private const int SampleSize = 3;

    private readonly IReadOnlyDictionary<string, StickerPack> packs;
    private readonly IReadOnlyDictionary<string, IQuoteSource> quoteSources;
    private readonly IRefreshStickerPacks refreshStickerPacks;
    private readonly MarketSchedule schedule;
    private readonly TimeProvider timeProvider;

    public RefreshTradingStickerPacks(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        IRefreshStickerPacks refreshStickerPacks,
        MarketSchedule schedule,
        TimeProvider timeProvider)
    {
        this.packs = packs;
        this.quoteSources = quoteSources;
        this.refreshStickerPacks = refreshStickerPacks;
        this.schedule = schedule;
        this.timeProvider = timeProvider;
    }

    // Сбой одного набора не мешает обновить остальные: ошибки собираются и выбрасываются в конце
    public async Task ExecuteAsync(
        CancellationToken cancellationToken)
    {
        var now = this.timeProvider.GetLocalNow();
        if (!this.schedule.IsOpen(now))
        {
            return;
        }

        var tradingPacks = new List<string>();
        var failures = new List<Exception>();

        foreach (var pack in this.packs.Values)
        {
            try
            {
                if (await this.IsTradingAsync(
                        pack: pack,
                        today: now.ToDateOnly(),
                        cancellationToken: cancellationToken))
                {
                    tradingPacks.Add(pack.Key);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failures.Add(ex);
            }
        }

        if (tradingPacks.Count > 0)
        {
            try
            {
                await this.refreshStickerPacks.ExecuteAsync(tradingPacks, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failures.Add(ex);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(
                message: "Trading sticker packs are not refreshed",
                innerExceptions: failures);
        }
    }

    // Набор торгуется, если у одной из случайных бумаг его биржи есть цена за сегодня.
    // Бумаги с другим источником, например курсы валют, торгуются по своему расписанию и не учитываются
    private async Task<bool> IsTradingAsync(
        StickerPack pack,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var tickers = pack.Companies
            .Where(company => company.QuoteSourceKey == pack.QuoteSourceKey)
            .Select(company => company.Ticker)
            .ToArray();

        Random.Shared.Shuffle(tickers);

        foreach (var ticker in tickers.Take(SampleSize))
        {
            var latest = await this.quoteSources[pack.QuoteSourceKey].GetLatestAsync(
                ticker: ticker,
                day: today,
                cancellationToken: cancellationToken);

            if (latest.Moment.ToDateOnly() == today)
            {
                return true;
            }
        }

        return false;
    }
}
