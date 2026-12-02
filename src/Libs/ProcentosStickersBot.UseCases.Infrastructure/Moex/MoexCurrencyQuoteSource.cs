namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.UseCases.Ports;

// Индикативные курсы валют Мосбиржи: два значения в торговый день; тикер -- коды двух валют подряд, USDRUB
public sealed class MoexCurrencyQuoteSource : IQuoteSource
{
    private const int CurrencyCodeLength = 3;

    // Выходные и праздники подряд: дальше назад последний курс не ищем
    private const int MaxDaysBack = 10;

    private readonly HttpClient client;
    private readonly TimeZoneInfo timeZone;

    public MoexCurrencyQuoteSource(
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
        var rates = await this.GetRatesAsync(
            ticker: ticker,
            from: day.AddDays(-MaxDaysBack),
            till: day,
            cancellationToken: cancellationToken);

        if (rates.Count == 0)
        {
            throw new InvalidOperationException($"No rates of {ticker} for {MaxDaysBack} days before {day}");
        }

        return rates[^1];
    }

    public async Task<IReadOnlyList<PricePoint>> GetHistoryAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        return await this.GetRatesAsync(
            ticker: ticker,
            from: from,
            till: till,
            cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<PricePoint>> GetRatesAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        if (ticker.Length != CurrencyCodeLength * 2)
        {
            throw new ArgumentException($"Currency pair {ticker} should be two currency codes, like USDRUB", nameof(ticker));
        }

        var rates = await MoexIss.GetRowsAsync<IndicativeRate>(
            client: this.client,
            path: $"statistics/engines/futures/markets/indicativerates/securities/{ticker[..CurrencyCodeLength]}/{ticker[CurrencyCodeLength..]}.json"
                + $"?iss.only=securities,securities.cursor&securities.columns=tradedate,tradetime,rate&from={MoexIss.Format(from)}&till={MoexIss.Format(till)}",
            table: "securities",
            cancellationToken: cancellationToken);

        return [.. rates.Select(rate => new PricePoint(
            Moment: this.timeZone.StartOfDay(rate.TradeDate) + rate.TradeTime.ToTimeSpan(),
            Price: rate.Rate))];
    }

    private sealed record IndicativeRate(
        DateOnly TradeDate,
        TimeOnly TradeTime,
        double Rate);
}
