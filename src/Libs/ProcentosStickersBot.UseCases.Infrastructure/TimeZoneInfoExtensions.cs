namespace ProcentosStickersBot.UseCases.Infrastructure;

using System.Globalization;

public static class TimeZoneInfoExtensions
{
    // Биржа пишет местное время без смещения: читаем его как часы в поясе биржи
    public static DateTimeOffset ParseLocalTime(
        this TimeZoneInfo timeZone,
        string value)
    {
        var clock = DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

        return new DateTimeOffset(clock.Ticks, timeZone.GetUtcOffset(clock));
    }

    public static DateTimeOffset StartOfDay(
        this TimeZoneInfo timeZone,
        DateOnly day)
    {
        var midnight = new DateTimeOffset(day.Year, day.Month, day.Day, 0, 0, 0, TimeSpan.Zero);

        return new DateTimeOffset(midnight.Ticks, timeZone.GetUtcOffset(midnight));
    }
}
