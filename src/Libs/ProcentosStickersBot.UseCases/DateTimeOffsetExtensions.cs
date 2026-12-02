namespace ProcentosStickersBot.UseCases;

public static class DateTimeOffsetExtensions
{
    public static DateOnly ToDateOnly(
        this DateTimeOffset moment)
    {
        return new DateOnly(moment.Year, moment.Month, moment.Day);
    }
}
