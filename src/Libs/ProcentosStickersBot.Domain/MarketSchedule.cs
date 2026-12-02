namespace ProcentosStickersBot.Domain;

public sealed record MarketSchedule(
    TimeSpan Open,
    TimeSpan Close,
    TimeSpan Period)
{
    public bool IsOpen(
        DateTimeOffset now)
    {
        return now.TimeOfDay >= this.Open && now.TimeOfDay < this.Close;
    }

    public DateTimeOffset NextOpening(
        DateTimeOffset now)
    {
        var opening = now - now.TimeOfDay + this.Open;

        return opening > now ? opening : opening.AddDays(1);
    }
}
