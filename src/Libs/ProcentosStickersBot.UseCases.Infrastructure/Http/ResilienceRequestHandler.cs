namespace ProcentosStickersBot.UseCases.Infrastructure.Http;

using Polly;
using Polly.Timeout;

public class ResilienceRequestHandler : DelegatingHandler
{
    private readonly ResiliencePipeline<HttpResponseMessage> pipeline;

    public ResilienceRequestHandler(
        HttpMessageHandler innerHandler,
        ResiliencePipeline<HttpResponseMessage> pipeline)
        : base(innerHandler)
    {
        this.pipeline = pipeline;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await this.pipeline.ExecuteAsync(
                callback: async ct =>
                {
                    var response = await base.SendAsync(request, ct);

                    // Таймаут внутри DelegatingHandler покрывает запрос только до получения заголовков ответа:
                    // тело HttpClient буферизует уже после возврата из хендлера, а Timeout = Infinite.
                    await response.Content.ReadAsByteArrayAsync(ct);
                    return response;
                },
                cancellationToken: cancellationToken);
        }
        catch (TimeoutRejectedException ex)
        {
            throw new HttpRequestException(
                message: $"{request.Method} {request.RequestUri} timed out",
                inner: ex);
        }
    }
}
