using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using OpenQA.Selenium;
using ProcentosStickersBot.Model;
using ProcentosStickersBot.Settings;
using Serilog;
using Telegram.Bot.Exceptions;

namespace ProcentosStickersBot.Service
{
    public class ProcentosStickersBotServiceBl
    {
        private readonly StickerController _stickerController;
        private readonly BrowserDriverController _browserDriverController;
        private readonly DrawController _drawController;
        private readonly CompanyController _companyController;
        private readonly TemplateStickerSettings _templateStickerSettings;
        private readonly Dictionary<string, StickerPackSettings> _stickerPackSettings;
        private readonly ILogger _logger;

        private readonly string _redPercentColor = "#c8331b";
        private readonly string _greenPercentColor = "#377d2a";

        public ProcentosStickersBotServiceBl(StickerController stickerController,
            BrowserDriverController browserDriverController,
            DrawController drawController,
            CompanyController companyController,
            TemplateStickerSettings templateStickerSettings,
            Dictionary<string, StickerPackSettings> stickerPackSettings,
            ILogger logger)
        {
            _stickerController = stickerController;
            _browserDriverController = browserDriverController;
            _drawController = drawController;
            _companyController = companyController;
            _templateStickerSettings = templateStickerSettings;
            _stickerPackSettings = stickerPackSettings;
            _logger = logger;
        }

        public async Task CreateStickerPackAsync(string packKey)
        {
            try
            {
                var fileId = await _stickerController.GetStickerFileIdForImageAsync(_stickerPackSettings[packKey].MainStickerSettings.Path);

                await _stickerController.CreateNewStickerSetAsync(_stickerPackSettings[packKey].Name,
                    _stickerPackSettings[packKey].Title,
                    fileId, 
                    _stickerPackSettings[packKey].MainStickerSettings.Emojis);

                _logger.Information($"Sticker set \"{packKey}\" has created successfully...");
            }
            catch (StickerSetNameExistsException ex)
            {
                _logger.Error(ex, $"Sticker set \"{packKey}\" name already exist...");
            }
        }

        public async Task DeleteStickerPackAsync(string packKey)
        {
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            _logger.Information($"Start sticker pack \"{packKey}\" deleting...");

            var stickerSet = (await _stickerController.GetStickerSetAsync(_stickerPackSettings[packKey].Name)).Stickers;

            for (var i = 3; i < stickerSet.Length; ++i)
            {
                await _stickerController.DeleteStickerFromSetSetAsync(stickerSet[i].FileId);
                _logger.Information($"Sticker {stickerSet[i].FileId} has deleted from \"{packKey}\" sticker pack...");
            }

            _logger.Information($"Stop sticker pack \"{packKey}\" deleting...");
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
        }

        public async Task<Dictionary<string, Company>> UpdateStickerPackAsync(string packKey)
        {
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            _logger.Information($"Start sticker pack \"{packKey}\" updating...");

            var tickerList = _stickerPackSettings[packKey].CompanyInfoDictionary.OrderByDescending(x => x.Value.Rating).ThenBy(x => x.Value.Name).Select(s => s.Key);

            var companyDictionary = new Dictionary<string, Company>();
            foreach (var ticker in tickerList)
            {
                var company = await _companyController.FillCompanyAsync(_stickerPackSettings[packKey].ApiKey, ticker);
                company.CurrencySymbol = _stickerPackSettings[packKey].CompanyInfoDictionary[ticker].CurrencySymbol;
                company.Emojis = _stickerPackSettings[packKey].CompanyInfoDictionary[ticker].Emojis;
                company.Name = _stickerPackSettings[packKey].CompanyInfoDictionary[ticker].Name;
                companyDictionary.Add(ticker, company);

                _logger.Information($"Sticker {ticker} has updated for \"{packKey}\" sticker pack...");
            }

            _logger.Information($"Stop sticker pack \"{packKey}\" updating...");
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");

            return companyDictionary;
        }

        public async Task UploadStickerPackAsync(string packKey, Dictionary<string, Company> companyDictionary)
        {
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            _logger.Information($"Start sticker pack \"{packKey}\" uploading...");

            foreach (var (ticker, company) in companyDictionary)
            {
                var isNegativePercent = company.PercentChangeForYear.Contains("-");

                // Create and save chart by history data set.
                _drawController.CreateChartAndSave(company.HistoryDataSet, isNegativePercent ? ChartColor.Red : ChartColor.Green);

                // Fill template and save sticker svg.
                var template =
                    (await File.ReadAllTextAsync(_templateStickerSettings.TemplateSvgPath))
                    .Replace("[IndexName]", packKey)
                    .Replace("[CurrencySymbol]", company.CurrencySymbol)
                    .Replace("[Date]", company.StickerSettings.DateLabel)
                    .Replace("[Time]", company.StickerSettings.TimeLabel)
                    .Replace("[Percent]", company.PercentChangeForYear)
                    .Replace("[PercentColor]", isNegativePercent ? _redPercentColor : _greenPercentColor)
                    .Replace("[CurrentPrice]", company.CurrentPrice)
                    .Replace("[Ticker]", ticker)
                    .Replace("[Name]", company.Name)
                    .Replace("[FontSize]", GetFontSizeForSticker(company.Name.Length))
                    .Replace("[MaxPrice]", company.MaxPriceForYear)
                    .Replace("[MiddlePrice]", company.MiddlePriceForYear)
                    .Replace("[MinPrice]", company.MinPriceForYear)
                    .Replace("[MiddleDateLabel]", company.StickerSettings.MiddleDateLabel)
                    .Replace("[EndDateLabel]", company.StickerSettings.EndDateLabel)
                    .Replace("[Width]", company.StickerSettings.ChartWidth)
                    .Replace("[TranslateByX]", company.StickerSettings.ChartTranslateByX)
                    .Replace("[PercentWidth1]", company.StickerSettings.PercentWidth1)
                    .Replace("[PercentWidth2]", company.StickerSettings.PercentWidth2);
                await File.WriteAllTextAsync(_templateStickerSettings.ReadySvgPath, template);

                // Open sticker svg by chrome driver, take screenshot and save sticker png.
                _browserDriverController
                    .Navigate(Path.Combine(Directory.GetCurrentDirectory(), _templateStickerSettings.ReadySvgPath));

                _browserDriverController
                    .TakeScreenShotAndSave(_templateStickerSettings.ReadyPngPath, ScreenshotImageFormat.Png);

                // Crop sticker png to telegram format.
                _drawController
                    .CropImageAndSave(_templateStickerSettings.ReadyPngPath, ImageFormat.Png, SmoothingMode.HighQuality);

                var timeout = 10;
                while (true)
                {
                    try
                    {
                        // Upload sticker to telegram server and add to sticker set.
                        var fileId = await _stickerController.GetStickerFileIdForImageAsync(_templateStickerSettings.ReadyPngPath);
                        await _stickerController.AddStickerToSetSetAsync(_stickerPackSettings[packKey].Name, fileId, company.Emojis);
                        break;
                    }
                    catch (Exception)
                    {
                        if (timeout-- == 0)
                        {
                            throw;
                        }
                    }
                }

                _logger.Information($"Sticker {ticker} has uploaded for \"{packKey}\" sticker pack...");
            }

            _logger.Information($"Stop sticker pack \"{packKey}\" uploading...");
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
        }

        public async Task<bool> IsTradingDayAsync(string packKey, string ticker)
        {
           return await _companyController.IsTradingDayAsync(_stickerPackSettings[packKey].ApiKey, ticker);
        }

        // This function is used for correct sticker building. DO NOT EDIT!!!
        private string GetFontSizeForSticker(int nameLength)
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
}
