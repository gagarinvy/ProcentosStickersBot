namespace ProcentosStickersBot.UseCases.Infrastructure.Browser;

using OpenQA.Selenium.Chrome;
using ProcentosStickersBot.UseCases.Infrastructure.Svg;
using SkiaSharp;

public sealed class SeleniumRenderSvg : IDisposable
{
    private readonly ChromeDriver driver;
    private readonly StickerTemplateConfiguration frame;
    private readonly string svgPath;

    public SeleniumRenderSvg(
        ChromeDriver driver,
        StickerTemplateConfiguration frame,
        string svgPath)
    {
        this.driver = driver;
        this.frame = frame;
        this.svgPath = svgPath;
    }

    public byte[] Execute(
        string svg)
    {
        File.WriteAllText(this.svgPath, svg);
        this.driver.Navigate().GoToUrl(new Uri(this.svgPath));

        using var screenshot = SKBitmap.Decode(this.driver.GetScreenshot().AsByteArray);

        return this.Round(screenshot);
    }

    public void Dispose()
    {
        this.driver.Quit();
        this.driver.Dispose();
    }

    // Стикер вырезается из скриншота по рамке шаблона, углы скругляются, вокруг остаётся прозрачный фон
    private byte[] Round(
        SKBitmap screenshot)
    {
        using var surface = SKSurface.Create(new SKImageInfo(this.frame.ImageWidth, this.frame.ImageHeight));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var sticker = SKRect.Create(this.frame.StartStickerByX, this.frame.StartStickerByY, this.frame.StickerWidth, this.frame.StickerHeight);
        using var roundedSticker = new SKRoundRect(sticker, this.frame.CornerRadius / 2f);
        canvas.ClipRoundRect(roundedSticker, antialias: true);
        canvas.DrawBitmap(screenshot, 0, 0);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
