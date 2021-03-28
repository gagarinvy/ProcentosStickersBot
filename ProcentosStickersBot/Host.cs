using System;
using System.Linq;
using System.Threading.Tasks;
using Autofac;
using Newtonsoft.Json;
using ProcentosStickersBot.Service;
using ProcentosStickersBot.Service.Extensions;
using ProcentosStickersBot.Service.Schedule;
using ProcentosStickersBot.Settings;
using Serilog;
using IContainer = Autofac.IContainer;

namespace ProcentosStickersBot
{
    public class Host : IDisposable
    {
        private readonly ILogger _logger;
        private readonly Startup _startup;
        private bool _isDisposed;
        private bool _isInitialized;
        private IContainer _container;
        private int _tradingDayCheckCount = 10;
        private bool _isTradingDay;

        public Host(Startup startup)
        {
            _startup = startup;
            _logger = _startup.Logger;

            _logger.Information($"Host has loaded appsettings {JsonConvert.SerializeObject(_startup.AppSettings)}");
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _logger.Information("Host is disposed");
            }
        }

        public async Task RunAsync()
        {
            if (_isInitialized)
            {
                _logger.Warning("Host is tried to initialize one more time: ignoring");
                return;
            }

            try
            {
                _container = await _startup.ConfigureServicesAsync(new ContainerBuilder());
                _logger.Information("Host has loaded ioc containers");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Exception during loading ioc containers");
                throw;
            }

            _isInitialized = true;
            _logger.Information("Host is initialized");

            var appSettings = _container.Resolve<AppSettings>();
            var stickerController = _container.Resolve<StickerController>();

            var now = DateTimeExtensions.Now();
            await UpdateStickerPackAsync("MOEX", appSettings.StickerPackSettings["MOEX"], now);
            if (now.Hour < appSettings.ScheduleSettings.MarketOpenHourTime)
            {
                await UpdateStickerPackAsync("MOEX", appSettings.StickerPackSettings["MOEX"], now);
            }

            now = DateTimeExtensions.Now();
            var startHourTime = appSettings.ScheduleSettings.MarketOpenHourTime;
            var startMinuteTime = appSettings.ScheduleSettings.MarketOpenMinuteTime;
            if ((now.Hour > appSettings.ScheduleSettings.MarketOpenHourTime ||
                (now.Hour == appSettings.ScheduleSettings.MarketOpenHourTime && now.Minute > appSettings.ScheduleSettings.MarketOpenMinuteTime)) &&
                (now.Hour < appSettings.ScheduleSettings.MarketCloseHourTime ||
                (now.Minute == appSettings.ScheduleSettings.MarketCloseMinuteTime && now.Minute < appSettings.ScheduleSettings.MarketCloseMinuteTime)))
            {
                startHourTime = now.Hour;
                startMinuteTime = now.Minute + 1;
            }

            ProcentosScheduler.IntervalInMinutes(startHourTime,
                startMinuteTime,
                appSettings.ScheduleSettings.TimePeriod,
                async () =>
                {
                    try
                    {
                        await RunStickerPackAsync("MOEX", appSettings);
                    }
                    catch (Exception ex)
                    {
                        foreach (var chatId in appSettings.TelegramBotSettings.ChatIdList)
                        {
                            await stickerController.BotClient
                                .SendTextMessageAsync(chatId, $"Что-то пошло не так :( Текст ошибки: {ex}")
                                .ConfigureAwait(false);
                        }

                        _logger.Error(ex, "Exception during run sticker pack");
                    }

                });
        }

        private async Task RunStickerPackAsync(string name, AppSettings appSettings)
        {
            var now = DateTimeExtensions.Now();
            var stopTime = new DateTime(now.Year, now.Month, now.Day, appSettings.ScheduleSettings.MarketCloseHourTime, appSettings.ScheduleSettings.MarketCloseMinuteTime, 0, 0);
            var isNeedReset = now > stopTime;

            if (!isNeedReset && !_isTradingDay)
            {
                var businessLogic = _container.Resolve<ProcentosStickersBotServiceBl>();
                _isTradingDay = await businessLogic.IsTradingDayAsync(name, "MOEX", now);

                if (!_isTradingDay)
                {
                    if (_tradingDayCheckCount > 0)
                    {
                        --_tradingDayCheckCount;
                        return;
                    }

                    isNeedReset = true;
                }
            }
            
            if (isNeedReset)
            {
                var newStartTime = new DateTime(now.Year, now.Month, now.Day, appSettings.ScheduleSettings.MarketOpenHourTime, appSettings.ScheduleSettings.MarketOpenMinuteTime, 0, 0);
                if (now.Hour > newStartTime.Hour)
                {
                    newStartTime = newStartTime.AddDays(1);
                }

                _isTradingDay = false;
                _tradingDayCheckCount = 10;

                SchedulerService.Timer.Change(newStartTime - now, TimeSpan.FromMinutes(appSettings.ScheduleSettings.TimePeriod));
                return;
            }

            await UpdateStickerPackAsync(name, appSettings.StickerPackSettings[name], now);
        }

        private async Task UpdateStickerPackAsync(string name, StickerPackSettings stickerPackSettings, DateTime now)
        {
            var businessLogic = _container.Resolve<ProcentosStickersBotServiceBl>();
            var tickerList = stickerPackSettings.CompanyInfoDictionary.OrderBy(x => x.Value.Name).Select(s => s.Key);

            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            var companyDictionary = await businessLogic.UpdateStickerPackAsync(name, tickerList, now);

            _logger.Information("-----------------------------------------------------");
            await businessLogic.DeleteStickerPackAsync(name);
            _logger.Information("-----------------------------------------------------");

            foreach (var (key, value) in companyDictionary)
            {
                value.Emojis = stickerPackSettings.CompanyInfoDictionary[key].Emojis;
                value.Name = stickerPackSettings.CompanyInfoDictionary[key].Name;
            }

            var dateString = now.ToString("dd.MM.yyyy");
            var timeString = now.AddMinutes(-15).ToString("HH:mm");
            await businessLogic.UploadStickerPackAsync(name, companyDictionary, dateString, timeString);
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
        }
    }
}
