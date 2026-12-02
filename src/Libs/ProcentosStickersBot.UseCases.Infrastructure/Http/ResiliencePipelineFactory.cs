namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

using System.Net;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Polly.Timeout;

public static class ResiliencePipelineFactory
{
    public static ResiliencePipeline<HttpResponseMessage> Create(
        TimeSpan timeout,
        int retryCount,
        ILogger logger)
    {
        return new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = retryCount,
                Delay = TimeSpan.FromMilliseconds(500),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutRejectedException>()
                    .HandleResult(response => (int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests),
                OnRetry = args =>
                {
                    logger.LogWarning(
                        args.Outcome.Exception,
                        "Attempt {Attempt} failed with {StatusCode}, retry in {Delay}",
                        args.AttemptNumber + 1,
                        args.Outcome.Result?.StatusCode,
                        args.RetryDelay);
                    args.Outcome.Result?.Dispose();

                    return default;
                },
            })
            .AddTimeout(timeout)
            .Build();
    }
}
