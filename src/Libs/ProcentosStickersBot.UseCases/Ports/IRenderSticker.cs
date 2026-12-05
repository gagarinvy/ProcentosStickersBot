namespace ProcentosStickersBot.UseCases.Ports;

public interface IRenderSticker
{
    byte[] Execute(
        string packKey,
        StickerCard card);
}
