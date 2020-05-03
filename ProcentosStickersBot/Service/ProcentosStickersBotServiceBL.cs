using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using OpenQA.Selenium;
using ProcentosStickersBot.Model;
using ProcentosStickersBot.Settings;
using Serilog;
using Telegram.Bot.Exceptions;

namespace ProcentosStickersBot.Service
{
    public class ProcentosStickersBotServiceBL
    {
        private readonly StickerController _stickerController;
        private readonly BrowserDriverController _browserDriverController;
        private readonly DrawController _drawController;
        private readonly CompanyController _companyController;
        private readonly StickerPackSettings _stickerPackSettings;
        private readonly ILogger _logger;

        private readonly string _redPercentColor = "#c8331b";
        private readonly string _greenPercentColor = "#377d2a";

        public ProcentosStickersBotServiceBL(StickerController stickerController,
            BrowserDriverController browserDriverController,
            DrawController drawController,
            CompanyController companyController,
            StickerPackSettings stickerPackSettings,
            ILogger logger)
        {
            _stickerController = stickerController;
            _browserDriverController = browserDriverController;
            _drawController = drawController;
            _companyController = companyController;
            _stickerPackSettings = stickerPackSettings;
            _logger = logger;
        }

        public async Task CreateStickerPackAsync()
        {
            try
            {
                await _stickerController.CreateNewStickerSetAsync(_stickerPackSettings.Name,
                    _stickerPackSettings.Title,
                    _stickerPackSettings.MainStickerSettings.FileId,
                    _stickerPackSettings.MainStickerSettings.Emojis);

                _logger.Information("Sticker set created successfully");
            }
            catch (StickerSetNameExistsException ex)
            {
                _logger.Error(ex, "Sticker set name already exist");
            }
        }

        public async Task DeleteStickerPackAsync()
        {
            _logger.Information("Start delete sticker pack");

            var stickerSet = (await _stickerController.GetStickerSetAsync(_stickerPackSettings.Name)).Stickers;

            //await _stickerController.AddStickerToSetSetAsync(_stickerPackSettings.Name, _stickerPackSettings.MainStickerSettings.FileId, _stickerPackSettings.MainStickerSettings.Emojis);
            var i = 0;
            foreach (var sticker in stickerSet)
            {
                if (i == 0)
                {
                    ++i;
                    continue;
                }

                await _stickerController.DeleteStickerFromSetSetAsync(sticker.FileId);
                _logger.Information($"Sticker {sticker.FileId} deleted");
            }

            _logger.Information("Stop delete sticker pack");
        }

        public async Task<Dictionary<string, Company>> UpdateStickerPackAsync(IEnumerable<string> tickerList)
        {
            _logger.Information("Start update sticker pack");

            var companyDictionary = new Dictionary<string, Company>();
            foreach (var ticker in tickerList)
            {
                var company = await _companyController.FillCompanyAsync(ticker);
                companyDictionary.Add(ticker, company);

                _logger.Information($"Sticker {ticker} updated");
            }

            _logger.Information("Stop update sticker pack");

            return companyDictionary;
        }

        public async Task UploadStickerPackAsync(Dictionary<string, Company> companyDictionary, string dateString, string timeString)
        {
            _logger.Information("Start upload sticker pack");

            foreach (var (ticker, company) in companyDictionary)
            {
                var isNegativePercent = company.ChangePercentForYear.Contains("-");

                //Create and save chart by history data set
                _drawController.CreateChartAndSave(company.HistoryDataSet, isNegativePercent ? ChartColor.Red : ChartColor.Green);

                // Fill template and save sticker svg
                var template =
                    (await File.ReadAllTextAsync(_stickerPackSettings.TemplateStickerSettings.TemplateSvgPath))
                    .Replace("[Date]", dateString)
                    .Replace("[Time]", timeString)
                    .Replace("[Percent]", company.ChangePercentForYear)
                    .Replace("[PercentColor]", isNegativePercent ? _redPercentColor : _greenPercentColor)
                    .Replace("[CurrentPrice]", company.CurrentPrice)
                    .Replace("[Ticker]", ticker)
                    .Replace("[Name]", company.Name)
                    .Replace("[MaxPrice]", company.MaxPriceForYear)
                    .Replace("[MiddlePrice]", company.MiddlePriceForYear)
                    .Replace("[MinPrice]", company.MinPriceForYear)
                    .Replace("[DateLabel1]", company.StickerSettings.DateLabel1)
                    .Replace("[DateLabel2]", company.StickerSettings.DateLabel2)
                    .Replace("[Width]", company.StickerSettings.ChartWidth)
                    .Replace("[TranslateByX]", company.StickerSettings.ChartTranslateByX);
                await File.WriteAllTextAsync(_stickerPackSettings.TemplateStickerSettings.ReadySvgPath, template);

                // Open sticker svg by chrome driver, take screenshot and save sticker png
                _browserDriverController
                    .Navigate(Path.Combine(Directory.GetCurrentDirectory(), _stickerPackSettings.TemplateStickerSettings.ReadySvgPath));

                _browserDriverController
                    .TakeScreenShotAndSave(_stickerPackSettings.TemplateStickerSettings.ReadyPngPath, ScreenshotImageFormat.Png);

                // Crop sticker png to telegram format
                _drawController
                    .CropImageAndSave(_stickerPackSettings.TemplateStickerSettings.ReadyPngPath, ImageFormat.Png, SmoothingMode.HighQuality);

                // Upload sticker to telegram server and add to sticker set
                var fileId = await _stickerController.GetStickerFileIdForImageAsync(_stickerPackSettings.TemplateStickerSettings.ReadyPngPath);
                await _stickerController.AddStickerToSetSetAsync(_stickerPackSettings.Name, fileId, company.Emojis);

                _logger.Information($"Sticker {ticker} uploaded");
            }

            _logger.Information("Stop upload sticker pack");
        }
    }
}
