namespace ProcentosStickersBot.UseCases.Infrastructure.Moex;

using ProcentosStickersBot.UseCases.Ports;

public static class MoexCurrencyQuoteSourceFactory
{
    public static IQuoteSource Create(
        HttpClient client,
        TimeZoneInfo timeZone)
    {
        return new MoexCurrencyQuoteSource(
            client: client,
            timeZone: timeZone);
    }
}
