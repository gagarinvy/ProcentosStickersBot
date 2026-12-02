namespace ProcentosStickersBot.Worker;

using System.Globalization;
using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases;
using ProcentosStickersBot.UseCases.Infrastructure;
using ProcentosStickersBot.UseCases.Infrastructure.Browser;
using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Infrastructure.Messenger;
using ProcentosStickersBot.UseCases.Infrastructure.Quotes;
using ProcentosStickersBot.UseCases.Infrastructure.Svg;
using ProcentosStickersBot.UseCases.Ports;

internal static class CompositionRoot
{
    public static IServiceCollection AddProcentosStickersBot(
        this IServiceCollection services,
        Configuration configuration)
    {
        var timeProvider = new ExchangeTimeProvider(TimeZoneInfo.FindSystemTimeZoneById(configuration.Schedule.TimeZone));

        var schedule = CreateMarketSchedule(configuration.Schedule);

        var packs = configuration.StickerPacks.ToDictionary(
            pair => pair.Key,
            pair => CreateStickerPack(
                key: pair.Key,
                configuration: pair.Value));

        var botClient = TelegramBotClientFactory.Create(
            botToken: configuration.TelegramBot.Token,
            proxy: configuration.TelegramProxy);

        var botIdentity = new TelegramBotIdentity(botClient);

        var chat = TelegramChatFactory.Create(
            client: botClient,
            identity: botIdentity);

        // Источники котировок общие у поиска торговых наборов и обновления: по одному HttpClient на биржу
        services.AddSingleton<IReadOnlyDictionary<string, IQuoteSource>>(sp => configuration.QuoteSources.ToDictionary(
            pair => pair.Key,
            pair => JsonPathQuoteSourceFactory.Create(
                configuration: pair.Value,
                timeZone: timeProvider.LocalTimeZone,
                logger: sp.GetRequiredService<ILogger<JsonPathQuoteSource>>())));

        // Браузер регистрируется отдельно, чтобы контейнер закрыл его при остановке
        services.AddSingleton(_ => SeleniumRenderSvgFactory.Create(
            driverDirectory: configuration.Browser.DriverDirectory,
            arguments: configuration.Browser.Arguments,
            frame: configuration.StickerTemplate));

        services.AddSingleton(sp => RefreshStickerPacksFactory.Create(
            packs: packs,
            quoteSources: sp.GetRequiredService<IReadOnlyDictionary<string, IQuoteSource>>(),
            renderSticker: SvgRenderStickerFactory.Create(
                chart: ScottPlotDrawChartFactory.Create(),
                template: SvgStickerTemplateFactory.Create(
                    templateSvgPath: configuration.StickerTemplate.SvgPath,
                    culture: CultureInfo.GetCultureInfo(configuration.StickerTemplate.Culture)),
                browser: sp.GetRequiredService<SeleniumRenderSvg>()),
            stickerSets: TelegramStickerSetsFactory.Create(
                client: botClient,
                identity: botIdentity,
                ownerUserId: configuration.TelegramBot.OwnerUserId,
                logger: sp.GetRequiredService<ILogger<TelegramStickerSets>>()),
            timeProvider: timeProvider,
            logger: sp.GetRequiredService<ILogger<RefreshStickerPacks>>()));

        services.AddHostedService(sp => new StickerPacksWorker(
            refreshStickerPacks: sp.GetRequiredService<IRefreshStickerPacks>(),
            refreshTradingStickerPacks: RefreshTradingStickerPacksFactory.Create(
                findTradingStickerPacks: FindTradingStickerPacksFactory.Create(
                    packs: packs,
                    quoteSources: sp.GetRequiredService<IReadOnlyDictionary<string, IQuoteSource>>(),
                    timeProvider: timeProvider),
                refreshStickerPacks: sp.GetRequiredService<IRefreshStickerPacks>(),
                schedule: schedule,
                timeProvider: timeProvider),
            reportFailure: ReportFailureFactory.Create(
                chatIds: configuration.TelegramBot.ChatIds,
                chat: chat),
            packKeys: packs.Keys,
            retryDelay: schedule.Period,
            timeProvider: timeProvider,
            logger: sp.GetRequiredService<ILogger<StickerPacksWorker>>()));

        services.AddHostedService(sp => new TelegramUpdatesWorker(
            client: botClient,
            answerMessage: AnswerMessageFactory.Create(
                packs: packs,
                chat: chat),
            logger: sp.GetRequiredService<ILogger<TelegramUpdatesWorker>>()));

        return services;
    }

    private static MarketSchedule CreateMarketSchedule(
        ScheduleConfiguration configuration)
    {
        return new MarketSchedule(
            Open: configuration.Open,
            Close: configuration.Close,
            Period: configuration.Period);
    }

    private static StickerPack CreateStickerPack(
        string key,
        StickerPackConfiguration configuration)
    {
        return new StickerPack(
            Key: key,
            SetName: configuration.SetName,
            MainStickerId: configuration.MainStickerId,
            QuoteSourceKey: configuration.QuoteSource,
            Companies: [.. configuration.Companies.Select(pair => new Company(
                Ticker: pair.Key,
                Name: pair.Value.Name,
                Emoji: pair.Value.Emoji,
                CurrencySymbol: pair.Value.CurrencySymbol,
                Rating: pair.Value.Rating))]);
    }
}
