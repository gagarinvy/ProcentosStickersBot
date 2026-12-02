namespace ProcentosStickersBot.UseCases.Infrastructure.Quotes;

using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ProcentosStickersBot.Domain;
using ProcentosStickersBot.UseCases.Ports;

public sealed class JsonPathQuoteSource : IQuoteSource
{
    private const string UnixFormat = "unix";

    // Выходные и праздники подряд: дальше назад последнюю цену не ищем
    private const int MaxDaysBack = 10;

    private readonly HttpClient client;
    private readonly QuoteApiConfiguration configuration;
    private readonly TimeZoneInfo timeZone;

    public JsonPathQuoteSource(
        HttpClient client,
        QuoteApiConfiguration configuration,
        TimeZoneInfo timeZone)
    {
        this.client = client;
        this.configuration = configuration;
        this.timeZone = timeZone;
    }

    public async Task<PricePoint> GetLatestAsync(
        string ticker,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        for (var daysBack = 0; daysBack <= MaxDaysBack; daysBack++)
        {
            var json = await this.LoadAsync(
                query: this.configuration.CurrentData,
                ticker: ticker,
                from: day.AddDays(-daysBack),
                till: day.AddDays(-daysBack),
                cancellationToken: cancellationToken);

            var price = (double?)json.SelectToken(this.configuration.CurrentData.PriceJsonPath);
            var moment = this.ParseMoment(json.SelectToken(this.configuration.CurrentData.DateJsonPath));

            if (price is { } latestPrice && moment is { } latestMoment)
            {
                return new PricePoint(
                    Moment: latestMoment,
                    Price: latestPrice);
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
        var history = new List<PricePoint>();

        // Биржа отдаёт историю страницами: следующая страница начинается со дня после последней полученной цены
        while (from < till)
        {
            var json = await this.LoadAsync(
                query: this.configuration.HistoryData,
                ticker: ticker,
                from: from,
                till: till,
                cancellationToken: cancellationToken);

            var prices = json.SelectTokens(this.configuration.HistoryData.PriceJsonPath).Select(token => (double?)token).ToList();
            var moments = json.SelectTokens(this.configuration.HistoryData.DateJsonPath).Select(this.ParseMoment).ToList();
            var page = moments
                .Zip(prices)
                .Where(pair => pair.First != null && pair.Second != null)
                .Select(pair => new PricePoint(
                    Moment: pair.First.GetValueOrDefault(),
                    Price: pair.Second.GetValueOrDefault()))
                .ToList();

            if (page.Count == 0)
            {
                break;
            }

            history.AddRange(page);

            var next = page[^1].Moment.ToDateOnly().AddDays(1);
            if (next <= from)
            {
                break;
            }

            from = next;
        }

        return history;
    }

    private async Task<JObject> LoadAsync(
        JsonPathQuery query,
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken)
    {
        var uri = query.Uri
            .Replace("[ticker]", ticker, StringComparison.Ordinal)
            .Replace("[from]", this.FormatDay(from), StringComparison.Ordinal)
            .Replace("[till]", this.FormatDay(till.AddDays(this.configuration.DateTimeFormat == UnixFormat ? 1 : 0)), StringComparison.Ordinal);

        using var response = await this.client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();

        // Даты читаются строками: разбор в DateTime привязал бы их к часовому поясу сервера
        using var reader = new JsonTextReader(new StringReader(await response.Content.ReadAsStringAsync(cancellationToken)))
        {
            DateParseHandling = DateParseHandling.None,
        };

        return await JObject.LoadAsync(reader, cancellationToken);
    }

    private string FormatDay(
        DateOnly day)
    {
        if (this.configuration.DateTimeFormat != UnixFormat)
        {
            return day.ToString(this.configuration.DateTimeFormat, CultureInfo.InvariantCulture);
        }

        var midnight = new DateTimeOffset(day.Year, day.Month, day.Day, 0, 0, 0, TimeSpan.Zero);
        return (midnight - this.timeZone.GetUtcOffset(midnight)).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    }

    private DateTimeOffset? ParseMoment(
        JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null)
        {
            return null;
        }

        if (this.configuration.DateTimeFormat == UnixFormat)
        {
            return TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds((long)token), this.timeZone);
        }

        // Биржа пишет местное время без смещения: читаем его как часы в поясе биржи
        var clock = DateTimeOffset.Parse(((string?)token).FailIfNull(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        return new DateTimeOffset(clock.Ticks, this.timeZone.GetUtcOffset(clock));
    }
}
