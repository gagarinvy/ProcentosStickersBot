namespace ProcentosStickersBot.UseCases.Infrastructure.Charts;

using ProcentosStickersBot.Domain;
using ScottPlot;

// График занимает всю картинку; шаблон стикера растягивает её в прямоугольник между подписями и отметками дат
public sealed class ScottPlotDrawChart
{
    // Поля вокруг данных в долях их размаха: толщина линии и точки на краях не обрезаются краем картинки
    public const double HorizontalPadding = 0.01;
    public const double VerticalPadding = 0.04;

    // Картинка примерно в размере прямоугольника графика на стикере: при сильном сжатии Svg.Skia теряет тонкую линию
    private const int ImageWidth = 450;
    private const int ImageHeight = 180;

    private static readonly Color Green = new(55, 125, 42);
    private static readonly Color Red = new(200, 51, 27);

    public byte[] Execute(
        IReadOnlyList<PricePoint> history,
        Trend trend)
    {
        var xs = history.Select(point => (double)point.Moment.ToUnixTimeSeconds()).ToArray();
        var ys = history.Select(point => point.Price).ToArray();

        var plot = new Plot();

        var scatter = plot.Add.Scatter(
            xs: xs,
            ys: ys,
            color: trend == Trend.Falling ? Red : Green);
        scatter.LineWidth = 2;
        scatter.MarkerSize = 2.4f;

        plot.Layout.Frameless();
        plot.HideGrid();
        plot.FigureBackground.Color = Colors.Transparent;
        plot.DataBackground.Color = Colors.Transparent;

        var xPadding = (xs.Max() - xs.Min()) * HorizontalPadding;
        var yPadding = Math.Max((ys.Max() - ys.Min()) * VerticalPadding, double.Epsilon);
        plot.Axes.SetLimits(
            left: xs.Min() - xPadding,
            right: xs.Max() + xPadding,
            bottom: ys.Min() - yPadding,
            top: ys.Max() + yPadding);

        return plot.GetImageBytes(ImageWidth, ImageHeight, ImageFormat.Png);
    }
}
