namespace ProcentosStickersBot.Domain.UseCases;

public interface IRefreshTradingStickerPacks
{
    Task ExecuteAsync(
        CancellationToken cancellationToken);
}
