namespace ProcentosStickersBot.Domain;

public sealed record Company(
    string Ticker,
    string Name,
    string Emoji,
    string CurrencySymbol,
    double Rating,
    string QuoteSourceKey);
