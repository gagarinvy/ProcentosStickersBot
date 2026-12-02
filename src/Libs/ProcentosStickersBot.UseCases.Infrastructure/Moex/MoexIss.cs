namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using System.Text.Json;
using ProcentosStickersBot.UseCases.Infrastructure.Http;

// ISS отдаёт таблицы колонками и строками; порядок колонок задаёт параметр <таблица>.columns в запросе
internal static class MoexIss
{
    public static async Task<IReadOnlyList<JsonElement[]>> GetRowsAsync(
        HttpClient client,
        string path,
        string table,
        CancellationToken cancellationToken)
    {
        var rows = new List<JsonElement[]>();
        var start = 0;

        while (true)
        {
            var response = await client.GetFromJsonOrThrowAsync<Dictionary<string, Table>>(
                path: $"{path}&iss.meta=off&start={start}",
                cancellationToken: cancellationToken);

            rows.AddRange(response[table].Data);

            // Длинные выборки идут страницами: курсор хранит начало страницы, число строк всего и размер страницы
            if (!response.TryGetValue($"{table}.cursor", out var cursor))
            {
                return rows;
            }

            var position = cursor.Data[0];
            start = position[0].GetInt32() + position[2].GetInt32();

            if (start >= position[1].GetInt32())
            {
                return rows;
            }
        }
    }

    public static string Format(
        DateOnly day)
    {
        return day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed record Table(
        JsonElement[][] Data);
}
