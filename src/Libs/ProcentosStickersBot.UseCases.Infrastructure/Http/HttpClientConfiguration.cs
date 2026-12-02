namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

public sealed class HttpClientConfiguration
{
    public TimeSpan PooledConnectionLifetime { get; set; } = TimeSpan.FromMinutes(2);

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    public int RetryCount { get; set; } = 5;
}
