namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using SkiaSharp;

public static class SkiaRenderSvgFactory
{
    public static SkiaRenderSvg Create(
        string fontsPath,
        StickerTemplateConfiguration frame)
    {
        var typefaces = Directory
            .GetFiles(Path.GetFullPath(fontsPath, AppContext.BaseDirectory), "*.ttf")
            .ToDictionary(
                file => Path.GetFileNameWithoutExtension(file),
                file => SKTypeface.FromFile(file),
                StringComparer.Ordinal);

        return new SkiaRenderSvg(
            fonts: new FontFilesTypefaceProvider(typefaces),
            frame: frame);
    }
}
