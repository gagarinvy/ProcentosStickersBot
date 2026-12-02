namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;
using Serilog;

public sealed class RefreshStickerPacks : IRefreshStickerPacks
{
    // Первые стикеры набора постоянные, обновляются только стикеры компаний после них
    private const int PinnedStickerCount = 3;

    private readonly IReadOnlyDictionary<string, StickerPack> packs;
    private readonly IReadOnlyDictionary<string, IQuoteSource> quoteSources;
    private readonly IRenderSticker renderSticker;
    private readonly IStickerSets stickerSets;
    private readonly TimeProvider timeProvider;
    private readonly ILogger logger;

    public RefreshStickerPacks(
        IReadOnlyDictionary<string, StickerPack> packs,
        IReadOnlyDictionary<string, IQuoteSource> quoteSources,
        IRenderSticker renderSticker,
        IStickerSets stickerSets,
        TimeProvider timeProvider,
        ILogger logger)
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
        // Котировки собираются и стикеры рисуются до изменения набора: если подведёт биржа или отрисовка, набор останется прежним
        var cards = await this.LoadCardsAsync(
            pack: pack,
            cancellationToken: cancellationToken);

        var stickers = cards
            .Select(card => (Card: card, Png: this.renderSticker.Execute(pack.Key, card)))
            .ToList();

        await this.UploadAsync(
            pack: pack,
            stickers: stickers,
            cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<StickerCard>> LoadCardsAsync(
        StickerPack pack,
        CancellationToken cancellationToken)
    {
        var companies = pack.Companies
            .OrderByDescending(company => company.Rating)
            .ThenBy(company => company.Name, StringComparer.Ordinal);

        var cards = new List<StickerCard>();
        foreach (var company in companies)
        {
            var quoteSource = this.quoteSources[company.QuoteSourceKey];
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

            this.logger.Information(
                "Quotes of {Ticker} for sticker pack {Pack} are loaded",
                company.Ticker,
                pack.Key);
        }

        return cards;
    }

    // Стикеры заменяются на своих местах, поэтому набор не пустеет на время обновления
    private async Task UploadAsync(
        StickerPack pack,
        IReadOnlyList<(StickerCard Card, byte[] Png)> stickers,
        CancellationToken cancellationToken)
    {
        var stickerIds = await this.stickerSets.GetStickerIdsAsync(pack.SetName, cancellationToken);
        var replaceableIds = stickerIds.Skip(PinnedStickerCount).ToList();

        for (var index = 0; index < stickers.Count; index++)
        {
            var (card, png) = stickers[index];
            if (index < replaceableIds.Count)
            {
                await this.stickerSets.ReplaceStickerAsync(
                    setName: pack.SetName,
                    stickerId: replaceableIds[index],
                    png: png,
                    emoji: card.Company.Emoji,
                    cancellationToken: cancellationToken);
            }
            else
            {
                await this.stickerSets.AddStickerAsync(
                    setName: pack.SetName,
                    png: png,
                    emoji: card.Company.Emoji,
                    cancellationToken: cancellationToken);
            }

            this.logger.Information(
                "Sticker {Ticker} is uploaded to sticker pack {Pack}",
                card.Company.Ticker,
                pack.Key);
        }

        // Компаний в наборе стало меньше: лишние старые стикеры удаляются
        foreach (var stickerId in replaceableIds.Skip(stickers.Count))
        {
            await this.stickerSets.DeleteStickerAsync(stickerId, cancellationToken);
        }
    }
}
