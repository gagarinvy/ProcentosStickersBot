namespace ProcentosStickersBot.UseCases.Ports;

using ProcentosStickersBot.Domain;

public interface IQuoteSource
{
    Task<PricePoint> GetLatestAsync(
        string ticker,
        DateOnly day,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PricePoint>> GetHistoryAsync(
        string ticker,
        DateOnly from,
        DateOnly till,
        CancellationToken cancellationToken);
}
