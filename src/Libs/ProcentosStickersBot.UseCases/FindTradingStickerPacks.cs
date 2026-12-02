namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public sealed class FindTradingStickerPacks : IFindTradingStickerPacks
{
    private const int SampleSize = 3;

    // Курсы валют котируются и в дни, когда биржа закрыта, по ним торговый день не определить
    private static readonly HashSet<string> AlwaysQuotedTickers = ["RUB=X", "EURRUB=X", "CNYRUB=X", "CHFRUB=X", "GBPRUB=X"];

    private readonly IReadOnlyDictionary<string, StickerPack> packs;
    private readonly IReadOnlyDictionary<string, IQuoteSource> quoteSources;
    private readonly TimeProvider timeProvider;

    public FindTradingStickerPacks(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        TimeProvider timeProvider)
    {
        this.packs = packs;
        this.quoteSources = quoteSources;
        this.timeProvider = timeProvider;
    }

    public async Task<IReadOnlyCollection<string>> ExecuteAsync(
    CancellationToken cancellationToken)
    {
        var today = this.timeProvider.GetLocalNow().ToDateOnly();
        var tradingPacks = new List<string>();

        foreach (var pack in this.packs.Values)
        {
            if (await this.IsTradingAsync(
                    pack: pack,
                    today: today,
                    cancellationToken: cancellationToken))
            {
                tradingPacks.Add(pack.Key);
            }
        }

        return tradingPacks;
    }

    private async Task<bool> IsTradingAsync(
        StickerPack pack,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var tickers = pack.Companies
            .Select(company => company.Ticker)
            .Where(ticker => !AlwaysQuotedTickers.Contains(ticker))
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
