namespace ProcentosStickersBot.UseCases.Infrastructure.Quotes;

using ProcentosStickersBot.UseCases.Infrastructure.Http;

public sealed class QuoteApiConfiguration
{
    public JsonPathQuery HistoryData { get; set; } = new();

    public JsonPathQuery CurrentData { get; set; } = new();

    // Формат дат в запросе: строка формата для DateOnly или "unix" для секунд Unix
    public string DateTimeFormat { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public HttpClientConfiguration HttpClient { get; set; } = new();
}

public sealed class JsonPathQuery
{
    // Шаблон с подстановками [ticker], [from] и [till]
    public string Uri { get; set; } = string.Empty;

    public string PriceJsonPath { get; set; } = string.Empty;

    public string DateJsonPath { get; set; } = string.Empty;
}
