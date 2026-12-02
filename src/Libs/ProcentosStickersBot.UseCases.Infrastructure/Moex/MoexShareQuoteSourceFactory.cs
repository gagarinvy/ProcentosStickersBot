namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using ProcentosStickersBot.UseCases.Ports;

public static class MoexShareQuoteSourceFactory
{
    public static IQuoteSource Create(
        HttpClient client,
        TimeZoneInfo timeZone)
    {
        return new MoexShareQuoteSource(
            client: client,
            timeZone: timeZone);
    }
}
