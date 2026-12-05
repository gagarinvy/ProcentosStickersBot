namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using SkiaSharp;
using Svg.Skia.TypefaceProviders;

// Шрифты шаблона берутся из файлов: в контейнере системных шрифтов нет
public sealed class FontFilesTypefaceProvider : ITypefaceProvider
{
    private readonly IReadOnlyDictionary<string, SKTypeface> typefaces;

    public FontFilesTypefaceProvider(
        IReadOnlyDictionary<string, SKTypeface> typefaces)
    {
        this.typefaces = typefaces;
    }

    // Svg.Skia передаёт font-family целиком, списком через запятую: "Montserrat-Regular, Montserrat".
    // Берётся первое знакомое имя: имя файла (Montserrat-SemiBold) или семейство с ближайшим весом (Montserrat, 600)
    public SKTypeface? FromFamilyName(
        string fontFamily,
        SKFontStyleWeight fontWeight,
        SKFontStyleWidth fontWidth,
        SKFontStyleSlant fontStyle)
    {
        var names = fontFamily
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(name => name.Trim('\'', '"'));

        foreach (var name in names)
        {
            if (this.typefaces.TryGetValue(name, out var byFileName))
            {
                return byFileName;
            }

            var byFamily = this.typefaces.Values
                .Where(typeface => typeface.FamilyName == name)
                .OrderBy(typeface => Math.Abs(typeface.FontWeight - (int)fontWeight))
                .FirstOrDefault();

            if (byFamily is not null)
            {
                return byFamily;
            }
        }

        return null;
    }
}
