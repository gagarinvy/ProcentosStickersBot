namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

public sealed class StickerTemplateConfiguration
{
    public string SvgPath { get; set; } = "StickerPack/template.svg";

    public string FontsPath { get; set; } = "StickerPack/Fonts";

    // Культура подписей дат на стикере
    public string Culture { get; set; } = "ru-RU";

    public int ImageWidth { get; set; } = 512;

    public int ImageHeight { get; set; } = 512;

    public int StickerWidth { get; set; } = 470;

    public int StickerHeight { get; set; } = 440;

    public int CornerRadius { get; set; } = 50;

    public int StartStickerByX { get; set; } = 21;

    public int StartStickerByY { get; set; } = 36;
}
