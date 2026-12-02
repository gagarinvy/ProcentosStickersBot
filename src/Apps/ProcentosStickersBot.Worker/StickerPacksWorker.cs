namespace ProcentosStickersBot.Worker;

using ProcentosStickersBot.Domain.UseCases;

internal sealed class StickerPacksWorker : BackgroundService
{
    // Через минуту после обновления на старте: если биржа закрыта, use case сразу отложит запуск до открытия
    private static readonly TimeSpan FirstRunDelay = TimeSpan.FromMinutes(1);

    private readonly IRefreshStickerPacks refreshStickerPacks;
    private readonly IRefreshTradingStickerPacks refreshTradingStickerPacks;
    private readonly IReportFailure reportFailure;
    private readonly IReadOnlyCollection<string> packKeys;
    private readonly TimeSpan retryDelay;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<StickerPacksWorker> logger;

    public StickerPacksWorker(
        IRefreshStickerPacks refreshStickerPacks,
        IRefreshTradingStickerPacks refreshTradingStickerPacks,
        IReportFailure reportFailure,
        IReadOnlyCollection<string> packKeys,
        TimeSpan retryDelay,
        TimeProvider timeProvider,
        ILogger<StickerPacksWorker> logger)
    {
        this.refreshStickerPacks = refreshStickerPacks;
        this.refreshTradingStickerPacks = refreshTradingStickerPacks;
        this.reportFailure = reportFailure;
        this.packKeys = packKeys;
        this.retryDelay = retryDelay;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await this.RunSafelyAsync(
            action: ct => this.refreshStickerPacks.ExecuteAsync(this.packKeys, ct),
            cancellationToken: stoppingToken);

        var nextRun = this.timeProvider.GetUtcNow() + FirstRunDelay;

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = nextRun - this.timeProvider.GetUtcNow();
            await Task.Delay(
                delay: delay > TimeSpan.Zero ? delay : TimeSpan.Zero,
                timeProvider: this.timeProvider,
                cancellationToken: stoppingToken);

            nextRun = this.timeProvider.GetUtcNow() + this.retryDelay;

            await this.RunSafelyAsync(
                action: async ct => nextRun = await this.refreshTradingStickerPacks.ExecuteAsync(ct),
                cancellationToken: stoppingToken);
        }
    }

    private async Task RunSafelyAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this.logger.LogError(ex, "Sticker packs refresh failed");
            await this.ReportAsync(
                message: ex.Message,
                cancellationToken: cancellationToken);
        }
    }

    private async Task ReportAsync(
        string message,
        CancellationToken cancellationToken)
    {
        try
        {
            await this.reportFailure.ExecuteAsync(message, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this.logger.LogError(ex, "Failure report is not sent");
        }
    }
}
