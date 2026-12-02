namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using System.Globalization;
using System.Text.Json;
using ProcentosStickersBot.UseCases.Infrastructure.Http;

// Ответ ISS в формате iss.json=extended: [{charsetinfo}, {"<таблица>": [строки], "<таблица>.cursor": [курсор]}]
internal static class MoexIss
{
    public static async Task<IReadOnlyList<TRow>> GetRowsAsync<TRow>(
        HttpClient client,
        string path,
        string table,
        CancellationToken cancellationToken)
    {
        var rows = new List<TRow>();
        var start = 0;

        while (true)
        {
            var blocks = await client.GetFromJsonOrThrowAsync<Dictionary<string, JsonElement>[]>(
                path: $"{path}&iss.json=extended&iss.meta=off&start={start}",
                cancellationToken: cancellationToken);

            var tables = blocks[^1];
            rows.AddRange(tables[table].Deserialize<TRow[]>(JsonSerializerOptions.Web).FailIfNull());

            // Длинные выборки идут страницами: курсор хранит начало страницы, число строк всего и размер страницы
            if (!tables.TryGetValue($"{table}.cursor", out var cursors))
            {
                return rows;
            }

            var cursor = cursors.Deserialize<Cursor[]>(JsonSerializerOptions.Web).FailIfNull()[0];
            start = cursor.Index + cursor.PageSize;

            if (start >= cursor.Total)
            {
                return rows;
            }
        }
    }

    public static string Format(
        DateOnly day)
    {
        return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private sealed record Cursor(
        int Index,
        int Total,
        int PageSize);
}
