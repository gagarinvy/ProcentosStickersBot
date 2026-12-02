namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

using System.Net.Http.Json;
using System.Text.Json;

public static class HttpClientExtensions
{
    private const int MaxBodyLength = 200;

    // Ошибка несёт адрес и начало ответа: по ней в чате видно, какой тикер и почему не загрузился
    public static async Task<T> GetFromJsonOrThrowAsync<T>(
        this HttpClient client,
        string path,
        CancellationToken cancellationToken)
        where T : class
    {
        using var response = await client.GetAsync(path, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            throw new HttpRequestException(
                message: $"GET {client.BaseAddress}{path} responded {(int)response.StatusCode}: {body[..Math.Min(MaxBodyLength, body.Length)]}",
                inner: null,
                statusCode: response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, cancellationToken);

        return result.FailIfNull();
    }
}
