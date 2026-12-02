namespace ProcentosStickersBot.UseCases.Ports;

public interface IChat
{
    Task SendMenuAsync(
        long chatId,
        string text,
        IReadOnlyList<string> buttons,
        CancellationToken cancellationToken);

    Task SendStickerAsync(
        long chatId,
        string stickerId,
        CancellationToken cancellationToken);

    Task SendStickerSetLinkAsync(
        long chatId,
        string setName,
        string text,
        CancellationToken cancellationToken);

    Task SendTextAsync(
        string chatId,
        string text,
        CancellationToken cancellationToken);
}
