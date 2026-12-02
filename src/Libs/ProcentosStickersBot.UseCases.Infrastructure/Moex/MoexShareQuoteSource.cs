namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using System.Text.Json;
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
            var candles = await MoexIss.GetRowsAsync(
                client: this.client,
                path: $"{Securities}/{ticker}/candles.json?iss.only=candles&candles.columns=close,end&from={date}&till={date}",
                table: "candles",
                cancellationToken: cancellationToken);

            if (candles.Count > 0)
            {
                var last = candles[^1];

                return new PricePoint(
                    Moment: this.timeZone.ParseLocalTime(last[1].GetString().FailIfNull()),
                    Price: last[0].GetDouble());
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
        var days = await MoexIss.GetRowsAsync(
            client: this.client,
            path: $"history/{Securities}/{ticker}.json?iss.only=history,history.cursor&history.columns=TRADEDATE,CLOSE&from={MoexIss.Format(from)}&till={MoexIss.Format(till)}",
            table: "history",
            cancellationToken: cancellationToken);

        // В дни без сделок цены закрытия нет
        return [.. days
            .Where(day => day[1].ValueKind == JsonValueKind.Number)
            .Select(day => new PricePoint(
                Moment: this.timeZone.ParseLocalTime(day[0].GetString().FailIfNull()),
                Price: day[1].GetDouble()))];
    }
}
