namespace ProcentosStickersBot.UseCases.Infrastructure;

// Местное время -- время биржи: GetLocalNow() возвращает часы в её поясе, в нём читаются котировки и считается расписание
public sealed class ExchangeTimeProvider : TimeProvider
{
    private readonly TimeZoneInfo timeZone;

    public ExchangeTimeProvider(
        TimeZoneInfo timeZone)
    {
        this.timeZone = timeZone;
    }

    public override TimeZoneInfo LocalTimeZone => this.timeZone;
}
