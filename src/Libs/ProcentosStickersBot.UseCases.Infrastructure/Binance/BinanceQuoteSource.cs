namespace ProcentosStickersBot.UseCases.Infrastructure.Binance;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Ports;

// Публичные рыночные данные Binance: свечи пары к USDT; тикер на стикере -- XXX-USD
public sealed class BinanceQuoteSource : IQuoteSource
{
    private const string TickerSuffix = "-USD";
    private const int OpenTimeIndex = 0;
    private const int CloseIndex = 4;

    // Binance отдаёт до 1000 свечей за запрос: дневных свечей за год меньше
    private const int MaxKlines = 1000;

    private readonly HttpClient client;
    private readonly TimeZoneInfo timeZone;

    public BinanceQuoteSource(
        HttpClient client,
        TimeZoneInfo timeZone)
    {
        this.client = client;
        this.timeZone = timeZone;
    }

    // Криптовалюта торгуется круглосуточно: последняя минутная свеча и есть текущая цена
    public async Task<PricePoint> GetLatestAsync(
        string ticker,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        var klines = await this.client.GetFromJsonOrThrowAsync<double[][]>(
            path: $"klines?symbol={ToSymbol(ticker)}&interval=1m&limit=1",
            cancellationToken: cancellationToken);

        return this.ToPricePoint(klines.Single());
    }

    public async Task<IReadOnlyList<PricePoint>> GetHistoryAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        var start = this.timeZone.StartOfDay(from).ToUnixTimeMilliseconds();
        var end = this.timeZone.StartOfDay(till.AddDays(1)).ToUnixTimeMilliseconds() - 1;

        var klines = await this.client.GetFromJsonOrThrowAsync<double[][]>(
            path: $"klines?symbol={ToSymbol(ticker)}&interval=1d&startTime={start}&endTime={end}&limit={MaxKlines}",
            cancellationToken: cancellationToken);

        return [.. klines.Select(this.ToPricePoint)];
    }

    private static string ToSymbol(
        string ticker)
    {
        if (!ticker.EndsWith(TickerSuffix, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Crypto ticker {ticker} should end with {TickerSuffix}", nameof(ticker));
        }

        return $"{ticker[..^TickerSuffix.Length]}USDT";
    }

    // Свеча -- массив [время открытия в мс, open, high, low, close, ...]; цены приходят строками,
    // и JsonSerializerOptions.Web читает их как числа
    private PricePoint ToPricePoint(
        double[] kline)
    {
        return new PricePoint(
            Moment: TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds((long)kline[OpenTimeIndex]), this.timeZone),
            Price: kline[CloseIndex]);
    }
}
