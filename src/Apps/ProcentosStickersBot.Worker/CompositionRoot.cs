namespace ProcentosStickersBot.Worker;

using System.Globalization;
using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases;
using ProcentosStickersBot.UseCases.Infrastructure;
using ProcentosStickersBot.UseCases.Infrastructure.Alpaca;
using ProcentosStickersBot.UseCases.Infrastructure.Binance;
using ProcentosStickersBot.UseCases.Infrastructure.Browser;
using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Infrastructure.Messenger;
using ProcentosStickersBot.UseCases.Infrastructure.Moex;
using ProcentosStickersBot.UseCases.Infrastructure.Svg;
using ProcentosStickersBot.UseCases.Ports;
using Serilog;

internal static class CompositionRoot
{
    public static IServiceCollection AddProcentosStickersBot(
        this IServiceCollection services,
        Configuration configuration,
        ILogger logger)
    {
        var timeProvider = new ExchangeTimeProvider(TimeZoneInfo.FindSystemTimeZoneById(configuration.Schedule.TimeZone));

        var schedule = CreateMarketSchedule(configuration.Schedule);

        var packs = configuration.StickerPacks
            .Where(pair => pair.Value.Enabled)
            .ToDictionary(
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

        var quoteSources = CreateQuoteSources(
            configuration: configuration,
            timeZone: timeProvider.LocalTimeZone,
            logger: logger);

        // Браузер регистрируется отдельно, чтобы контейнер закрыл его при остановке
        services.AddSingleton(_ => SeleniumRenderSvgFactory.Create(
            driverDirectory: configuration.Browser.DriverDirectory,
            arguments: configuration.Browser.Arguments,
            frame: configuration.StickerTemplate));

        services.AddSingleton(sp => RefreshStickerPacksFactory.Create(
            packs: packs,
            quoteSources: quoteSources,
            renderSticker: SvgRenderStickerFactory.Create(
                chart: ScottPlotDrawChartFactory.Create(),
                template: SvgStickerTemplateFactory.Create(
                    templateSvgPath: configuration.StickerTemplate.SvgPath,
                    culture: CultureInfo.GetCultureInfo(configuration.StickerTemplate.Culture)),
                browser: sp.GetRequiredService<SeleniumRenderSvg>()),
            stickerSets: TelegramStickerSetsFactory.Create(
                client: botClient,
                identity: botIdentity,
                ownerUserId: configuration.TelegramBot.OwnerUserId),
            timeProvider: timeProvider,
            logger: logger.ForContext<RefreshStickerPacks>()));

        services.AddHostedService(sp => new StickerPacksWorker(
            refreshStickerPacks: sp.GetRequiredService<IRefreshStickerPacks>(),
            refreshTradingStickerPacks: RefreshTradingStickerPacksFactory.Create(
                packs: packs,
                quoteSources: quoteSources,
                refreshStickerPacks: sp.GetRequiredService<IRefreshStickerPacks>(),
                schedule: schedule,
                timeProvider: timeProvider),
            reportFailure: ReportFailureFactory.Create(
                chatIds: configuration.TelegramBot.ChatIds,
                chat: chat),
            packKeys: packs.Keys,
            period: configuration.Schedule.Period,
            timeProvider: timeProvider,
            logger: logger.ForContext<StickerPacksWorker>()));

        services.AddHostedService(sp => new TelegramUpdatesWorker(
            client: botClient,
            answerMessage: AnswerMessageFactory.Create(
                packs: packs,
                chat: chat),
            logger: logger.ForContext<TelegramUpdatesWorker>()));

        return services;
    }

    // Ключи -- значения QuoteSource в настройках наборов и компаний
    private static Dictionary<string, IQuoteSource> CreateQuoteSources(
        Configuration configuration,
        TimeZoneInfo timeZone,
        ILogger logger)
    {
        // Акции и курсы валют Мосбиржи ходят через один клиент
        var moexClient = MoexHttpClientFactory.Create(
            configuration: configuration.Moex.HttpClient,
            logger: logger.ForContext<MoexShareQuoteSource>());

        return new Dictionary<string, IQuoteSource>
        {
            ["Moex"] = MoexShareQuoteSourceFactory.Create(
                client: moexClient,
                timeZone: timeZone),
            ["MoexCurrency"] = MoexCurrencyQuoteSourceFactory.Create(
                client: moexClient,
                timeZone: timeZone),
            ["Binance"] = BinanceQuoteSourceFactory.Create(
                httpClient: configuration.Binance.HttpClient,
                timeZone: timeZone,
                logger: logger.ForContext<BinanceQuoteSource>()),
            ["Alpaca"] = AlpacaQuoteSourceFactory.Create(
                keyId: configuration.Alpaca.KeyId,
                secretKey: configuration.Alpaca.SecretKey,
                httpClient: configuration.Alpaca.HttpClient,
                timeZone: timeZone,
                logger: logger.ForContext<AlpacaQuoteSource>()),
        };
    }

    private static MarketSchedule CreateMarketSchedule(
        ScheduleConfiguration configuration)
    {
        return new MarketSchedule(
            Open: configuration.Open,
            Close: configuration.Close);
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
                Rating: pair.Value.Rating,
                QuoteSourceKey: string.IsNullOrEmpty(pair.Value.QuoteSource) ? configuration.QuoteSource : pair.Value.QuoteSource))]);
    }
}
