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

    // Шаблон называет шрифт именем файла (Montserrat-SemiBold) или семейством с весом (Montserrat, 600)
    public SKTypeface? FromFamilyName(
        string fontFamily,
        SKFontStyleWeight fontWeight,
        SKFontStyleWidth fontWidth,
        SKFontStyleSlant fontStyle)
    {
        if (this.typefaces.TryGetValue(fontFamily, out var byFileName))
        {
            return byFileName;
        }

        return this.typefaces.Values
            .Where(typeface => typeface.FamilyName == fontFamily)
            .OrderBy(typeface => Math.Abs(typeface.FontWeight - (int)fontWeight))
            .FirstOrDefault();
    }
}
