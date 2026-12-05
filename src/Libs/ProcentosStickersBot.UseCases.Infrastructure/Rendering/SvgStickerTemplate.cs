namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using System.Globalization;
using System.Security;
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

    // Ширины самой широкой цифры (0) и запятой в Montserrat 16px: график начинается сразу за самой длинной подписью цены
    private const double PriceLabelDigitWidth = 10.59;
    private const double PriceLabelCommaWidth = 3.39;

    // Подписи цен меньше 1 показывают не меньше трёх значащих цифр, иначе у дешёвых монет выходит 0,0
    private const int SignificantDigits = 3;
    private const int LabelDecimals = 2;
    private const int CurrentPriceDecimals = 3;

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
        var minLabel = FormatPrice(minPrice, LabelDecimals);
        var middleLabel = FormatPrice((minPrice + maxPrice) / 2.0, LabelDecimals);
        var maxLabel = FormatPrice(maxPrice, LabelDecimals);

        var longestLabel = new[] { minLabel, middleLabel, maxLabel }.Max(label => label.Length);
        var chartLeft = PriceLabelLeft + ((longestLabel - 1) * PriceLabelDigitWidth) + PriceLabelCommaWidth + PriceLabelGap;

        // Картинка графика шире области данных на поля: прямоугольник расширяется на них же
        var xPadding = (ChartRight - chartLeft) * ScottPlotDrawChart.HorizontalPadding;
        var yPadding = (ChartBottom - ChartTop) * ScottPlotDrawChart.VerticalPadding;
        var percentLayout = PercentLayouts[percentLabel.Length];

        return new StringBuilder(this.template)
            .Replace("[AssetsUri]", this.assetsUri)
            .Replace("[ChartUri]", $"data:image/png;base64,{Convert.ToBase64String(chartPng)}")
            .Replace("[IndexName]", Escape(packKey))
            .Replace("[CurrencySymbol]", Escape(card.Company.CurrencySymbol))
            .Replace("[Date]", latest.Moment.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture))
            .Replace("[Time]", latest.Moment.ToString("HH:mm", CultureInfo.InvariantCulture))
            .Replace("[PercentColor]", card.Trend == Trend.Falling ? RedPercentColor : GreenPercentColor)
            .Replace("[PercentWidth1]", percentLayout.Width1)
            .Replace("[PercentWidth2]", percentLayout.Width2)
            .Replace("[Percent]", percentLabel)
            .Replace("[CurrentPrice]", FormatPrice(latest.Price, CurrentPriceDecimals))
            .Replace("[Ticker]", Escape(card.Company.Ticker))
            .Replace("[Name]", Escape(card.Company.Name))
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

    // Названия из настроек подставляются в XML: «AT&T» без экранирования сломал бы весь шаблон
    private static string Escape(
        string text)
    {
        return SecurityElement.Escape(text).FailIfNull();
    }

    private static string FormatPrice(
        double price,
        int decimals)
    {
        var significantDecimals = price is > 0 and < 1
            ? SignificantDigits - 1 - (int)Math.Floor(Math.Log10(price))
            : 0;

        return TrimZeros(Format(price, $"F{Math.Max(decimals, significantDecimals)}"));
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
