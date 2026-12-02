namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.UseCases.Ports;

// Акции основного режима торгов Мосбиржи (TQBR); тикер -- код бумаги на бирже
public sealed class MoexShareQuoteSource : IQuoteSource
{
    private const string Securities = "engines/stock/markets/shares/boards/TQBR/securities";

    // Выходные и праздники подряд: дальше назад последнюю цену не ищем
    private const int MaxDaysBack = 10;

    private readonly HttpClient client;
    private readonly TimeZoneInfo timeZone;

    public MoexShareQuoteSource(
        HttpClient client,
        TimeZoneInfo timeZone)
    {
        this.client = client;
        this.timeZone = timeZone;
    }

    public async Task<PricePoint> GetLatestAsync(
        string ticker,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        for (var daysBack = 0; daysBack <= MaxDaysBack; daysBack++)
        {
            var date = MoexIss.Format(day.AddDays(-daysBack));

            // Последняя свеча дня: её цена закрытия и время конца -- последняя цена
            var candles = await MoexIss.GetRowsAsync<Candle>(
                client: this.client,
                path: $"{Securities}/{ticker}/candles.json?iss.only=candles&candles.columns=close,end&from={date}&till={date}",
                table: "candles",
                cancellationToken: cancellationToken);

            if (candles.Count > 0)
            {
                return new PricePoint(
                    Moment: this.timeZone.ParseLocalTime(candles[^1].End),
                    Price: candles[^1].Close);
            }
        }

        throw new InvalidOperationException($"No quotes of {ticker} for {MaxDaysBack} days before {day}");
    }

    public async Task<IReadOnlyList<PricePoint>> GetHistoryAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        var days = await MoexIss.GetRowsAsync<TradingDay>(
            client: this.client,
            path: $"history/{Securities}/{ticker}.json?iss.only=history,history.cursor&history.columns=TRADEDATE,CLOSE&from={MoexIss.Format(from)}&till={MoexIss.Format(till)}",
            table: "history",
            cancellationToken: cancellationToken);

        var splits = await MoexIss.GetRowsAsync<Split>(
            client: this.client,
            path: $"statistics/engines/stock/splits/{ticker}.json?iss.only=splits",
            table: "splits",
            cancellationToken: cancellationToken);

        // В дни без сделок цены закрытия нет
        return [.. days
            .Where(day => day.Close is not null)
            .Select(day => new PricePoint(
                Moment: this.timeZone.StartOfDay(day.TradeDate),
                Price: day.Close.GetValueOrDefault() * SplitFactor(splits, day.TradeDate)))];
    }

    // Биржа не пересчитывает историю на сплиты: после сплита 1 к 10 прежние цены делятся на 10,
    // чтобы график и изменение за год сравнивали одинаковые акции
    private static double SplitFactor(
        IReadOnlyList<Split> splits,
        DateOnly day)
    {
        return splits
            .Where(split => split.TradeDate > day)
            .Aggregate(1.0, (factor, split) => factor * split.Before / split.After);
    }

    private sealed record Candle(
        double Close,
        string End);

    private sealed record TradingDay(
        DateOnly TradeDate,
        double? Close);

    private sealed record Split(
        DateOnly TradeDate,
        int Before,
        int After);
}
