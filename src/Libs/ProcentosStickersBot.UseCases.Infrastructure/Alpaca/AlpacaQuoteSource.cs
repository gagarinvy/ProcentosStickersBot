namespace ProcentosStickersBot.UseCases.Infrastructure.Alpaca;

using System.Text.Json.Serialization;
using ProcentosStickersBot.Domain;
using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Ports;

// Рыночные данные Alpaca по акциям США
public sealed class AlpacaQuoteSource : IQuoteSource
{
    private readonly HttpClient client;
    private readonly TimeZoneInfo timeZone;

    public AlpacaQuoteSource(
        HttpClient client,
        TimeZoneInfo timeZone)
    {
        this.client = client;
        this.timeZone = timeZone;
    }

    // Бесплатный тариф отдаёт последние сделки только с биржи IEX
    public async Task<PricePoint> GetLatestAsync(
        string ticker,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        var response = await this.client.GetFromJsonOrThrowAsync<LatestTradeResponse>(
            path: $"stocks/{ToSymbol(ticker)}/trades/latest?feed=iex",
            cancellationToken: cancellationToken);

        return new PricePoint(
            Moment: TimeZoneInfo.ConvertTime(response.Trade.T, this.timeZone),
            Price: response.Trade.P);
    }

    // История по всем биржам (SIP) бесплатна без последних 15 минут: без end Alpaca сама обрезает по ним период, а дату в end включила бы целиком
    // Дни после till отсекаются здесь
    // Цены пересчитаны на сплиты, чтобы график и изменение за год сравнивали одинаковые акции
    public async Task<IReadOnlyList<PricePoint>> GetHistoryAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        var symbol = ToSymbol(ticker);
        var history = new List<PricePoint>();
        var pageToken = string.Empty;

        do
        {
            var response = await this.client.GetFromJsonOrThrowAsync<BarsResponse>(
                path: $"stocks/bars?symbols={symbol}&timeframe=1Day&feed=sip&adjustment=split&limit=10000"
                    + $"&start={from:yyyy-MM-dd}&page_token={pageToken}",
                cancellationToken: cancellationToken);

            if (response.Bars.TryGetValue(symbol, out var bars))
            {
                history.AddRange(bars.Select(bar => new PricePoint(
                    Moment: TimeZoneInfo.ConvertTime(bar.T, this.timeZone),
                    Price: bar.C)));
            }

            pageToken = response.NextPageToken ?? string.Empty;
        }
        while (pageToken.Length > 0);

        return [.. history.Where(point => point.Moment.ToDateOnly() <= till)];
    }

    // Класс акции Alpaca пишет через точку: BRK-B -> BRK.B
    private static string ToSymbol(
        string ticker)
    {
        return ticker.Replace('-', '.');
    }

    private sealed record LatestTradeResponse(
        Trade Trade);

    private sealed record Trade(
        DateTimeOffset T,
        double P);

    private sealed record BarsResponse(
        Dictionary<string, Bar[]> Bars,
        [property: JsonPropertyName("next_page_token")] string? NextPageToken);

    private sealed record Bar(
        DateTimeOffset T,
        double C);
}
