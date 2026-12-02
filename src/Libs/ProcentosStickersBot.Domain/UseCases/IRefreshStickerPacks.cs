namespace ProcentosStickersBot.Domain.UseCases;

public interface IRefreshStickerPacks
{
    Task ExecuteAsync(
        IReadOnlyCollection<string> packKeys,
        CancellationToken cancellationToken);
}
