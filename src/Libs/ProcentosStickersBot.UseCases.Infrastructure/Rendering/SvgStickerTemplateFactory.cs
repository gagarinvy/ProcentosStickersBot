namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using System.Globalization;

public static class SvgStickerTemplateFactory
{
    public static SvgStickerTemplate Create(
        string templateSvgPath,
        CultureInfo culture)
    {
        var path = Path.GetFullPath(templateSvgPath, AppContext.BaseDirectory);

        // Svg рисуется из строки без базового адреса, поэтому картинки шаблона подключаются по абсолютному пути
        return new SvgStickerTemplate(
            template: File.ReadAllText(path),
            assetsUri: new Uri(Path.GetDirectoryName(path).FailIfNull()).AbsoluteUri,
            culture: culture);
    }
}
