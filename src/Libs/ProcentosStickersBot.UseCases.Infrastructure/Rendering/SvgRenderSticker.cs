namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Ports;

// Стикер -- svg-шаблон с графиком внутри, в png его переводит Svg.Skia
public sealed class SvgRenderSticker : IRenderSticker
{
    private readonly ScottPlotDrawChart chart;
    private readonly SvgStickerTemplate template;
    private readonly SkiaRenderSvg renderSvg;

    public SvgRenderSticker(
        ScottPlotDrawChart chart,
        SvgStickerTemplate template,
        SkiaRenderSvg renderSvg)
    {
        this.chart = chart;
        this.template = template;
        this.renderSvg = renderSvg;
    }

    public byte[] Execute(
        string packKey,
        StickerCard card)
    {
        var svg = this.template.Fill(
            packKey: packKey,
            card: card,
            chartPng: this.chart.Execute(card.History, card.Trend));

        return this.renderSvg.Execute(svg);
    }
}
