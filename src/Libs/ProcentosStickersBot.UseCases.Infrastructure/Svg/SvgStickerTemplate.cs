namespace ProcentosStickersBot.UseCases.Infrastructure.Svg;

using System.Globalization;
using System.Text;

public sealed class SvgStickerTemplate
{
    private const string RedPercentColor = "#c8331b";
    private const string GreenPercentColor = "#377d2a";

    // Подобраны под template.svg: ширина и сдвиг графика по длине самой длинной подписи цены
    private static readonly Dictionary<int, (string Width, string TranslateByX)> ChartLayouts = new()
    {
        [3] = ("430", "1199"),
        [4] = ("420", "1209"),
        [5] = ("410", "1219"),
        [6] = ("400", "1229"),
        [7] = ("390", "1239"),
        [8] = ("380", "1249"),
        [9] = ("370", "1259"),
    };

    // Подобраны под template.svg: ширина плашки процента по длине его подписи
    private static readonly Dictionary<int, (string Width1, string Width2)> PercentLayouts = new()
    {
        [3] = ("1534.001", "1288.001"),
        [4] = ("1527.001", "1282.001"),
        [5] = ("1521.001", "1276.001"),
        [6] = ("1515.001", "1270.001"),
        [7] = ("1509.001", "1264.001"),
        [8] = ("1503.001", "1258.001"),
        [9] = ("1496.001", "1251.001"),
        [10] = ("1490.001", "1245.001"),
    };

    private readonly string template;
    private readonly string assetsUri;
    private readonly CultureInfo culture;

    public SvgStickerTemplate(
        string template,
        string assetsUri,
        CultureInfo culture)
    {
        this.template = template;
        this.assetsUri = assetsUri;
        this.culture = culture;
    }

    public string Fill(
        string packKey,
        StickerCard card,
        byte[] chartPng)
    {
        var latest = card.History[^1];
        var percentLabel = card.Percent > 0
            ? TrimZeros($"+ {Format(card.Percent, "F")}")
            : TrimZeros(Format(card.Percent, "F"));

        var minPrice = card.History.Min(point => point.Price);
        var maxPrice = card.History.Max(point => point.Price);
        var minLabel = TrimZeros(Format(minPrice, "F"));
        var middleLabel = TrimZeros(Format((minPrice + maxPrice) / 2.0, "F"));
        var maxLabel = TrimZeros(Format(maxPrice, "F"));

        var chartLayout = ChartLayouts[new[] { minLabel, middleLabel, maxLabel }.Max(label => label.Length)];
        var percentLayout = PercentLayouts[percentLabel.Length];

        return new StringBuilder(this.template)
            .Replace("[AssetsUri]", this.assetsUri)
            .Replace("[ChartUri]", $"data:image/png;base64,{Convert.ToBase64String(chartPng)}")
            .Replace("[IndexName]", packKey)
            .Replace("[CurrencySymbol]", card.Company.CurrencySymbol)
            .Replace("[Date]", latest.Moment.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture))
            .Replace("[Time]", latest.Moment.ToString("HH:mm", CultureInfo.InvariantCulture))
            .Replace("[PercentColor]", card.Trend == Trend.Falling ? RedPercentColor : GreenPercentColor)
            .Replace("[PercentWidth1]", percentLayout.Width1)
            .Replace("[PercentWidth2]", percentLayout.Width2)
            .Replace("[Percent]", percentLabel)
            .Replace("[CurrentPrice]", TrimZeros(Format(latest.Price, "F3")))
            .Replace("[Ticker]", card.Company.Ticker)
            .Replace("[Name]", card.Company.Name)
            .Replace("[FontSize]", GetFontSize(card.Company.Name.Length))
            .Replace("[MaxPrice]", maxLabel)
            .Replace("[MiddlePrice]", middleLabel)
            .Replace("[MinPrice]", minLabel)
            .Replace("[MiddleDateLabel]", card.History[card.History.Count / 2].Moment.ToString("dd MMM", this.culture))
            .Replace("[EndDateLabel]", latest.Moment.ToString("dd MMM", this.culture))
            .Replace("[Width]", chartLayout.Width)
            .Replace("[TranslateByX]", chartLayout.TranslateByX)
            .ToString();
    }

    private static string Format(
        double value,
        string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    // 2.300 -> 2,3; 2.000 -> 2,0; -1.50 -> - 1,5
    private static string TrimZeros(
        string value)
    {
        var end = value.Length;
        while (value[end - 1] == '0' && value[end - 2] != '.')
        {
            end--;
        }

        return value[..end]
            .Replace(".", ",", StringComparison.Ordinal)
            .Replace("-", "- ", StringComparison.Ordinal);
    }

    // Подобрано под template.svg: длинное название иначе не влезает в стикер
    private static string GetFontSize(
        int nameLength)
    {
        if (nameLength <= 11)
        {
            return "32";
        }

        if (nameLength <= 13)
        {
            return "30";
        }

        return nameLength <= 15 ? "28" : "26";
    }
}
