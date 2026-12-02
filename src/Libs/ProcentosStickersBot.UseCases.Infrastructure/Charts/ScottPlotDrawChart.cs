namespace ProcentosStickersBot.UseCases.Infrastructure.Charts;

using ProcentosStickersBot.Domain;
using ScottPlot;
using SkiaSharp;

public sealed class ScottPlotDrawChart
{
    // Размеры подобраны под template.svg: картинка 873 × 428, сам график занимает её левый верхний угол
    private const int ImageWidth = 873;
    private const int ImageHeight = 428;
    private const int ChartWidth = 793;
    private const int ChartHeight = 368;

    private static readonly Color Green = new(55, 125, 42);
    private static readonly Color Red = new(200, 51, 27);

    public byte[] Execute(
        IReadOnlyList<PricePoint> history,
        Trend trend)
    {
        var plot = new Plot();

        var scatter = plot.Add.Scatter(
            xs: history.Select(point => (double)point.Moment.ToUnixTimeSeconds()).ToArray(),
            ys: history.Select(point => point.Price).ToArray(),
            color: trend == Trend.Falling ? Red : Green);
        scatter.LineWidth = 4;
        scatter.MarkerSize = 5;

        plot.Layout.Frameless();
        plot.HideGrid();
        plot.FigureBackground.Color = Colors.Transparent;
        plot.DataBackground.Color = Colors.Transparent;
        plot.Axes.Margins(horizontal: 0.05, vertical: 0.1);

        using var chart = SKBitmap.Decode(plot.GetImageBytes(ChartWidth, ChartHeight, ImageFormat.Png));
        using var surface = SKSurface.Create(new SKImageInfo(ImageWidth, ImageHeight));
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.DrawBitmap(chart, 0, 0);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
