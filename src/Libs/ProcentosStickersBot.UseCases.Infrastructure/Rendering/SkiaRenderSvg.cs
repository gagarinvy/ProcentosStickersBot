namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using SkiaSharp;
using Svg.Skia;
using Svg.Skia.TypefaceProviders;

// Рисует svg без браузера, шрифты берёт из файлов шаблона
public sealed class SkiaRenderSvg
{
    private readonly ITypefaceProvider fonts;
    private readonly StickerTemplateConfiguration frame;

    public SkiaRenderSvg(
        ITypefaceProvider fonts,
        StickerTemplateConfiguration frame)
    {
        this.fonts = fonts;
        this.frame = frame;
    }

    public byte[] Execute(
        string svg)
    {
        using var document = new SKSvg();
        document.Settings.TypefaceProviders.FailIfNull().Insert(0, this.fonts);
        var picture = document.FromSvg(svg).FailIfNull();

        using var surface = SKSurface.Create(new SKImageInfo(this.frame.ImageWidth, this.frame.ImageHeight));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        // Стикер вырезается по рамке шаблона, углы скругляются, вокруг остаётся прозрачный фон
        var sticker = SKRect.Create(this.frame.StartStickerByX, this.frame.StartStickerByY, this.frame.StickerWidth, this.frame.StickerHeight);
        using var roundedSticker = new SKRoundRect(sticker, this.frame.CornerRadius / 2f);
        canvas.ClipRoundRect(roundedSticker, antialias: true);
        canvas.DrawColor(SKColors.White);
        canvas.DrawPicture(picture);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
