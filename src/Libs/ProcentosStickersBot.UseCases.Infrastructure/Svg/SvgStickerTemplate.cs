namespace ProcentosStickersBot.UseCases.Infrastructure.Svg;

using System.Globalization;
using System.Text;
using ProcentosStickersBot.UseCases.Infrastructure.Charts;

public sealed class SvgStickerTemplate
{
    private const string RedPercentColor = "#c8331b";
    private const string GreenPercentColor = "#377d2a";

    // Координаты из template.svg: последняя точка графика -- на отметке конца периода,
    // максимум и минимум -- на верхней и нижней линиях сетки, над которыми стоят подписи цен
    private const double ChartRight = 458.3;
    private const double ChartTop = 247.5;
    private const double ChartBottom = 397.5;
    private const double PriceLabelLeft = 31;
    private const double PriceLabelGap = 8;

    // Ширина самой широкой подписи цены такой длины (Montserrat 16px): график начинается сразу за ней
    private static readonly Dictionary<int, double> PriceLabelWidths = new()
    {
        [3] = 24.6,
        [4] = 35.2,
        [5] = 45.8,
        [6] = 56.4,
        [7] = 66.9,
        [8] = 77.5,
        [9] = 88.1,
        [10] = 98.7,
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

        var chartLeft = PriceLabelLeft + PriceLabelWidths[new[] { minLabel, middleLabel, maxLabel }.Max(label => label.Length)] + PriceLabelGap;

        // Картинка графика шире области данных на поля: прямоугольник расширяется на них же
        var xPadding = (ChartRight - chartLeft) * ScottPlotDrawChart.HorizontalPadding;
        var yPadding = (ChartBottom - ChartTop) * ScottPlotDrawChart.VerticalPadding;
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
            .Replace("[ChartX]", FormatCoordinate(chartLeft - xPadding))
            .Replace("[ChartY]", FormatCoordinate(ChartTop - yPadding))
            .Replace("[ChartWidth]", FormatCoordinate(ChartRight - chartLeft + (2 * xPadding)))
            .Replace("[ChartHeight]", FormatCoordinate(ChartBottom - ChartTop + (2 * yPadding)))
            .ToString();
    }

    private static string Format(
        double value,
        string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string FormatCoordinate(
        double value)
    {
        return value.ToString("0.#", CultureInfo.InvariantCulture);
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
