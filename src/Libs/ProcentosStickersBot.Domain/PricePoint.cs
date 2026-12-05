namespace ProcentosStickersBot.Domain;

public sealed record PricePoint(
    DateTimeOffset Moment,
    double Price);
