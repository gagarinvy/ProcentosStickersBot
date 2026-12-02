namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;

public sealed class RefreshTradingStickerPacks : IRefreshTradingStickerPacks
{
    // Столько раз подряд торгов не нашлось -- значит, биржа сегодня закрыта, ждём следующего открытия
    private const int MaxIdleChecks = 3;

    private readonly IFindTradingStickerPacks findTradingStickerPacks;
    private readonly IRefreshStickerPacks refreshStickerPacks;
    private readonly MarketSchedule schedule;
    private readonly TimeProvider timeProvider;
    private int idleChecks;

    public RefreshTradingStickerPacks(
        IFindTradingStickerPacks findTradingStickerPacks,
        IRefreshStickerPacks refreshStickerPacks,
        MarketSchedule schedule,
        TimeProvider timeProvider)
    {
        this.findTradingStickerPacks = findTradingStickerPacks;
        this.refreshStickerPacks = refreshStickerPacks;
        this.schedule = schedule;
        this.timeProvider = timeProvider;
    }

    public async Task<DateTimeOffset> ExecuteAsync(
        CancellationToken cancellationToken)
    {
        var now = this.timeProvider.GetLocalNow();
        if (!this.schedule.IsOpen(now))
        {
            return this.schedule.NextOpening(now);
        }

        var tradingPacks = await this.findTradingStickerPacks.ExecuteAsync(cancellationToken);

        if (tradingPacks.Count == 0)
        {
            this.idleChecks++;
            if (this.idleChecks <= MaxIdleChecks)
            {
                return now + this.schedule.Period;
            }

            this.idleChecks = 0;
            return this.schedule.NextOpening(now);
        }

        this.idleChecks = 0;
        await this.refreshStickerPacks.ExecuteAsync(tradingPacks, cancellationToken);

        return now + this.schedule.Period;
    }
}
