namespace ProcentosStickersBot.Domain;

public sealed record MarketSchedule(
    TimeSpan Open,
    TimeSpan Close)
{
    public bool IsOpen(
        DateTimeOffset now)
    {
        return now.TimeOfDay >= this.Open && now.TimeOfDay < this.Close;
    }
}
