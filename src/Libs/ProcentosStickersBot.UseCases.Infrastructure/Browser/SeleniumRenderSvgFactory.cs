namespace ProcentosStickersBot.UseCases.Infrastructure.Browser;

using OpenQA.Selenium.Chrome;
using ProcentosStickersBot.UseCases.Infrastructure.Svg;

public static class SeleniumRenderSvgFactory
{
    public static SeleniumRenderSvg Create(
        string driverDirectory,
        IReadOnlyCollection<string> arguments,
        StickerTemplateConfiguration frame)
    {
        var options = new ChromeOptions();
        options.AddArguments(arguments);

        // Без каталога драйвера Selenium Manager сам найдёт или скачает chromedriver под установленный Chrome
        var service = string.IsNullOrEmpty(driverDirectory)
            ? ChromeDriverService.CreateDefaultService()
            : ChromeDriverService.CreateDefaultService(driverDirectory);

        var driver = new ChromeDriver(service, options, TimeSpan.FromMinutes(3));

        // Размер окна headless-Chrome зависит от версии и платформы, а скриншот должен покрыть стикер целиком
        driver.ExecuteCdpCommand(
            commandName: "Emulation.setDeviceMetricsOverride",
            commandParameters: new Dictionary<string, object?>
            {
                ["width"] = frame.ImageWidth,
                ["height"] = frame.ImageHeight,
                ["deviceScaleFactor"] = 1,
                ["mobile"] = false,
            });

        var workDirectory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "procentos-stickers"));

        return new SeleniumRenderSvg(
            driver: driver,
            frame: frame,
            svgPath: Path.Combine(workDirectory.FullName, "sticker.svg"));
    }
}
