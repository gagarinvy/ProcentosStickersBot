namespace ProcentosStickersBot.UseCases.Infrastructure.Svg;

using System.Globalization;

public static class SvgStickerTemplateFactory
{
    public static SvgStickerTemplate Create(
        string templateSvgPath,
        CultureInfo culture)
    {
        var path = Path.GetFullPath(templateSvgPath, AppContext.BaseDirectory);

        // Готовый svg пишется во временный каталог, поэтому картинки шаблона подключаются по абсолютному пути
        return new SvgStickerTemplate(
            template: File.ReadAllText(path),
            assetsUri: new Uri(Path.GetDirectoryName(path).FailIfNull()).AbsoluteUri,
            culture: culture);
    }
}
