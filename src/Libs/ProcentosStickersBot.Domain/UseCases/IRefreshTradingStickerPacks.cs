namespace ProcentosStickersBot.Domain.UseCases;

public interface IRefreshTradingStickerPacks
{
    // Возвращает время следующего запуска
    Task<DateTimeOffset> ExecuteAsync(
        CancellationToken cancellationToken);
}
