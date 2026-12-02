namespace ProcentosStickersBot.UseCases;

using Microsoft.Extensions.Logging;
using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public sealed class RefreshStickerPacks : IRefreshStickerPacks
{
    // Первые стикеры набора постоянные, обновляются только стикеры компаний после них
    private const int PinnedStickerCount = 3;

    private readonly IReadOnlyDictionary<string, StickerPack> packs;
    private readonly IReadOnlyDictionary<string, IQuoteSource> quoteSources;
    private readonly IRenderSticker renderSticker;
    private readonly IStickerSets stickerSets;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<RefreshStickerPacks> logger;

    public RefreshStickerPacks(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        IRenderSticker renderSticker,
        IStickerSets stickerSets,
        TimeProvider timeProvider,
        ILogger<RefreshStickerPacks> logger)
    {
        this.packs = packs;
        this.quoteSources = quoteSources;
        this.renderSticker = renderSticker;
        this.stickerSets = stickerSets;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    // Сбой одного набора не мешает обновить остальные: ошибки собираются и выбрасываются в конце
    public async Task ExecuteAsync(
        IReadOnlyCollection<string> packKeys,
        CancellationToken cancellationToken)
    {
        var failedPackKeys = new List<string>();
        var failures = new List<Exception>();

        foreach (var packKey in packKeys)
        {
            try
            {
                await this.RefreshAsync(
                    pack: this.packs[packKey],
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failedPackKeys.Add(packKey);
                failures.Add(ex);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(
                message: $"Sticker packs {string.Join(", ", failedPackKeys)} are not refreshed",
                innerExceptions: failures);
        }
    }

    private async Task RefreshAsync(
        StickerPack pack,
        CancellationToken cancellationToken)
    {
        // Котировки собираются до удаления стикеров: если биржа не ответит, старые стикеры останутся в наборе
        var cards = await this.LoadCardsAsync(
            pack: pack,
            cancellationToken: cancellationToken);

        await this.ClearAsync(
            pack: pack,
            cancellationToken: cancellationToken);

        await this.UploadAsync(
            pack: pack,
            cards: cards,
            cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<StickerCard>> LoadCardsAsync(
        StickerPack pack,
        CancellationToken cancellationToken)
    {
        var quoteSource = this.quoteSources[pack.QuoteSourceKey];
        var companies = pack.Companies
            .OrderByDescending(company => company.Rating)
            .ThenBy(company => company.Name, StringComparer.Ordinal);

        var cards = new List<StickerCard>();
        foreach (var company in companies)
        {
            var latest = await quoteSource.GetLatestAsync(
                ticker: company.Ticker,
                day: this.timeProvider.GetLocalNow().ToDateOnly(),
                cancellationToken: cancellationToken);

            var latestDay = latest.Moment.ToDateOnly();
            var history = await quoteSource.GetHistoryAsync(
                ticker: company.Ticker,
                from: latestDay.AddYears(-1),
                till: latestDay.AddDays(-1),
                cancellationToken: cancellationToken);

            cards.Add(StickerCard.Create(
                company: company,
                history: [.. history, latest]));

            this.logger.LogInformation(
                "Quotes of {Ticker} for sticker pack {Pack} are loaded",
                company.Ticker,
                pack.Key);
        }

        return cards;
    }

    private async Task ClearAsync(
        StickerPack pack,
        CancellationToken cancellationToken)
    {
        var stickerIds = await this.stickerSets.GetStickerIdsAsync(pack.SetName, cancellationToken);

        foreach (var stickerId in stickerIds.Skip(PinnedStickerCount))
        {
            await this.stickerSets.DeleteStickerAsync(stickerId, cancellationToken);
        }

        this.logger.LogInformation("Sticker pack {Pack} is cleared", pack.Key);
    }

    private async Task UploadAsync(
        StickerPack pack,
        IReadOnlyList<StickerCard> cards,
        CancellationToken cancellationToken)
    {
        foreach (var card in cards)
        {
            await this.stickerSets.AddStickerAsync(
                setName: pack.SetName,
                png: this.renderSticker.Execute(pack.Key, card),
                emoji: card.Company.Emoji,
                cancellationToken: cancellationToken);

            this.logger.LogInformation(
                "Sticker {Ticker} is uploaded to sticker pack {Pack}",
                card.Company.Ticker,
                pack.Key);
        }
    }
}
