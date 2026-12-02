namespace ProcentosStickersBot.UseCases.Infrastructure.Svg;

using ProcentosStickersBot.UseCases.Infrastructure.Browser;
using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Ports;

public static class SvgRenderStickerFactory
{
    public static IRenderSticker Create(
        ScottPlotDrawChart chart,
        SvgStickerTemplate template,
        SeleniumRenderSvg browser)
    {
        return new SvgRenderSticker(
            chart: chart,
            template: template,
            browser: browser);
    }
}
