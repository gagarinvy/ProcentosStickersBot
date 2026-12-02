namespace ProcentosStickersBot.Domain.UseCases;

public interface IFindTradingStickerPacks
{
    Task<IReadOnlyCollection<string>> ExecuteAsync(
        CancellationToken cancellationToken);
}
