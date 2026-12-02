namespace ProcentosStickersBot.UseCases.Infrastructure.Svg;

using ProcentosStickersBot.UseCases.Infrastructure.Browser;
using ProcentosStickersBot.UseCases.Infrastructure.Charts;
using ProcentosStickersBot.UseCases.Ports;

// Стикер -- svg-шаблон с графиком внутри, в png его переводит браузер
public sealed class SvgRenderSticker : IRenderSticker
{
    private readonly ScottPlotDrawChart chart;
    private readonly SvgStickerTemplate template;
    private readonly SeleniumRenderSvg browser;

    public SvgRenderSticker(
        ScottPlotDrawChart chart,
        SvgStickerTemplate template,
        SeleniumRenderSvg browser)
    {
        this.chart = chart;
        this.template = template;
        this.browser = browser;
    }

    public byte[] Execute(
        string packKey,
        StickerCard card)
    {
        var svg = this.template.Fill(
            packKey: packKey,
            card: card,
            chartPng: this.chart.Execute(card.History, card.Trend));

        return this.browser.Execute(svg);
    }
}
