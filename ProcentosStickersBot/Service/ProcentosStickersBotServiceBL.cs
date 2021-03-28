using System;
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

        public async Task CreateStickerPackAsync(string key)
        {
            try
            {
                await _stickerController.CreateNewStickerSetAsync(_stickerPackSettings[key].Name,
                    _stickerPackSettings[key].Title,
                    _stickerPackSettings[key].MainStickerSettings.FileId, 
                    _stickerPackSettings[key].MainStickerSettings.Emojis);

                _logger.Information("Sticker set has created successfully...");
            }
            catch (StickerSetNameExistsException ex)
            {
                _logger.Error(ex, "Sticker set name already exist...");
            }
        }

        public async Task DeleteStickerPackAsync(string key)
        {
            _logger.Information("Start sticker pack deleting...");

            var stickerSet = (await _stickerController.GetStickerSetAsync(_stickerPackSettings[key].Name)).Stickers;

            for (var i = 1; i < stickerSet.Length; ++i)
            {
                await _stickerController.DeleteStickerFromSetSetAsync(stickerSet[i].FileId);
                _logger.Information($"Sticker {stickerSet[i].FileId} has deleted...");
            }

            _logger.Information("Stop sticker pack deleting...");
        }

        public async Task<Dictionary<string, Company>> UpdateStickerPackAsync(string key, IEnumerable<string> tickerList, DateTime date)
        {
            _logger.Information("Start sticker pack updating...");

            var companyDictionary = new Dictionary<string, Company>();
            foreach (var ticker in tickerList)
            {
                var company = await _companyController.FillCompanyAsync(key, ticker, date);
                companyDictionary.Add(ticker, company);

                _logger.Information($"Sticker {ticker} has updated...");
            }

            _logger.Information("Stop sticker pack updating...");

            return companyDictionary;
        }

        public async Task UploadStickerPackAsync(string key, Dictionary<string, Company> companyDictionary, string dateString, string timeString)
        {
            _logger.Information("Start sticker pack uploading...");

            foreach (var (ticker, company) in companyDictionary)
            {
                var isNegativePercent = company.PercentChangeForYear.Contains("-");

                //Create and save chart by history data set
                _drawController.CreateChartAndSave(company.HistoryDataSet, isNegativePercent ? ChartColor.Red : ChartColor.Green);

                // Fill template and save sticker svg
                var template =
                    (await File.ReadAllTextAsync(_templateStickerSettings.TemplateSvgPath))
                    .Replace("[Date]", dateString)
                    .Replace("[Time]", timeString)
                    .Replace("[Percent]", company.PercentChangeForYear)
                    .Replace("[PercentColor]", isNegativePercent ? _redPercentColor : _greenPercentColor)
                    .Replace("[CurrentPrice]", company.CurrentPrice)
                    .Replace("[Ticker]", ticker)
                    .Replace("[Name]", company.Name)
                    .Replace("[MaxPrice]", company.MaxPriceForYear)
                    .Replace("[MiddlePrice]", company.MiddlePriceForYear)
                    .Replace("[MinPrice]", company.MinPriceForYear)
                    .Replace("[MiddleDateLabel]", company.StickerSettings.MiddleDateLabel)
                    .Replace("[EndDateLabel]", company.StickerSettings.EndDateLabel)
                    .Replace("[Width]", company.StickerSettings.ChartWidth)
                    .Replace("[TranslateByX]", company.StickerSettings.ChartTranslateByX);
                await File.WriteAllTextAsync(_templateStickerSettings.ReadySvgPath, template);

                // Open sticker svg by chrome driver, take screenshot and save sticker png
                _browserDriverController
                    .Navigate(Path.Combine(Directory.GetCurrentDirectory(), _templateStickerSettings.ReadySvgPath));

                _browserDriverController
                    .TakeScreenShotAndSave(_templateStickerSettings.ReadyPngPath, ScreenshotImageFormat.Png);

                // Crop sticker png to telegram format
                _drawController
                    .CropImageAndSave(_templateStickerSettings.ReadyPngPath, ImageFormat.Png, SmoothingMode.HighQuality);

                var timeout = 10;
                var check = true;
                while (check)
                {
                    try
                    {
                        // Upload sticker to telegram server and add to sticker set
                        var fileId = await _stickerController.GetStickerFileIdForImageAsync(_templateStickerSettings.ReadyPngPath);
                        await _stickerController.AddStickerToSetSetAsync(_stickerPackSettings[key].Name, fileId, company.Emojis);
                        check = false;
                    }
                    catch (Exception)
                    {
                        if (timeout-- == 0)
                        {
                            throw;
                        }
                    }
                }

                _logger.Information($"Sticker {ticker} has uploaded...");
            }

            _logger.Information("Stop sticker pack uploading...");
        }

        public async Task<bool> IsTradingDayAsync(string key, string ticker, DateTime date)
        {
           return await _companyController.IsTradingDayAsync(key, ticker, date);
        }
    }
}
