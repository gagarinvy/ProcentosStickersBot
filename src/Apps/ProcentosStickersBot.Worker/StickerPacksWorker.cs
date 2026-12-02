namespace ProcentosStickersBot.Worker;

using ProcentosStickersBot.Domain.UseCases;
using Serilog;

internal sealed class StickerPacksWorker : BackgroundService
{
    private readonly IRefreshStickerPacks refreshStickerPacks;
    private readonly IRefreshTradingStickerPacks refreshTradingStickerPacks;
    private readonly IReportFailure reportFailure;
    private readonly IReadOnlyCollection<string> packKeys;
    private readonly TimeSpan period;
    private readonly TimeProvider timeProvider;
    private readonly ILogger logger;

    public StickerPacksWorker(
        IRefreshStickerPacks refreshStickerPacks,
        IRefreshTradingStickerPacks refreshTradingStickerPacks,
        IReportFailure reportFailure,
        IReadOnlyCollection<string> packKeys,
        TimeSpan period,
        TimeProvider timeProvider,
        ILogger logger)
    {
        this.refreshStickerPacks = refreshStickerPacks;
        this.refreshTradingStickerPacks = refreshTradingStickerPacks;
        this.reportFailure = reportFailure;
        this.packKeys = packKeys;
        this.period = period;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        // На старте обновляются все наборы по последней цене, даже если биржа уже закрыта
        await this.RunSafelyAsync(
            action: ct => this.refreshStickerPacks.ExecuteAsync(this.packKeys, ct),
            cancellationToken: stoppingToken);

        using var timer = new PeriodicTimer(this.period, this.timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await this.RunSafelyAsync(
                action: ct => this.refreshTradingStickerPacks.ExecuteAsync(ct),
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
            this.logger.Error(ex, "Sticker packs refresh failed");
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
            this.logger.Error(ex, "Failure report is not sent");
        }
    }
}
