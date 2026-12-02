namespace ProcentosStickersBot.UseCases.Ports;

public interface IStickerSets
{
    Task<IReadOnlyList<string>> GetStickerIdsAsync(
        string setName,
        CancellationToken cancellationToken);

    Task AddStickerAsync(
        string setName,
        byte[] png,
        string emoji,
        CancellationToken cancellationToken);

    Task ReplaceStickerAsync(
        string setName,
        string stickerId,
        byte[] png,
        string emoji,
        CancellationToken cancellationToken);

    Task DeleteStickerAsync(
        string stickerId,
        CancellationToken cancellationToken);
}
