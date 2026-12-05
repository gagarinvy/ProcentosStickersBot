namespace ProcentosStickersBot.UseCases.Infrastructure.Rendering;

using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Ports;

public static class SvgRenderStickerFactory
{
    public static IRenderSticker Create(
        ScottPlotDrawChart chart,
        SvgStickerTemplate template,
        SkiaRenderSvg renderSvg)
    {
        return new SvgRenderSticker(
            chart: chart,
            template: template,
            renderSvg: renderSvg);
    }
}
