using System;
using System.Buffers;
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
        private bool _firstCheck = true;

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
            if (now.Hour < appSettings.ScheduleSettings.MarketOpenHourTime)
            {
                await UpdateStickerPackAsync(appSettings, now);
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
                        await RunStickerPackAsync(appSettings);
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

        private async Task RunStickerPackAsync(AppSettings appSettings)
        {
            var now = DateTimeExtensions.Now();
            var stopTime = new DateTime(now.Year, now.Month, now.Day, appSettings.ScheduleSettings.MarketCloseHourTime, appSettings.ScheduleSettings.MarketCloseMinuteTime, 0, 0);
            var isNeedReset = now > stopTime;

            if (!isNeedReset && _firstCheck)
            {
                var businessLogic = _container.Resolve<ProcentosStickersBotServiceBL>();
                var isTradingDay = false;
                var timeout = 10;
                while (timeout > 0)
                {
                    isTradingDay = await businessLogic.CheckTradingDayAsync("MOEX", now);

                    if (isTradingDay)
                    {
                        break;
                    }

                    await Task.Delay(30000);
                    --timeout;
                }

                isNeedReset = !isTradingDay;
                _firstCheck = false;
            }
            
            if (isNeedReset)
            {
                var newStartTime = new DateTime(now.Year, now.Month, now.Day, appSettings.ScheduleSettings.MarketOpenHourTime, appSettings.ScheduleSettings.MarketOpenMinuteTime, 0, 0);
                if (now.Hour > newStartTime.Hour)
                {
                    newStartTime = newStartTime.AddDays(1);
                }

                _firstCheck = true;

                SchedulerService.Timer.Change(newStartTime - now, TimeSpan.FromMinutes(appSettings.ScheduleSettings.TimePeriod));
                return;
            }

            await UpdateStickerPackAsync(appSettings, now);
        }

        private async Task UpdateStickerPackAsync(AppSettings appSettings, DateTime now)
        {
            var businessLogic = _container.Resolve<ProcentosStickersBotServiceBL>();
            var tickerList = appSettings.CompanyInfoDictionary.OrderBy(x => x.Value.Name).Select(s => s.Key);

            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            var companyDictionary = await businessLogic.UpdateStickerPackAsync(tickerList, now);

            _logger.Information("-----------------------------------------------------");
            await businessLogic.DeleteStickerPackAsync();
            _logger.Information("-----------------------------------------------------");

            foreach (var (key, value) in companyDictionary)
            {
                value.Emojis = appSettings.CompanyInfoDictionary[key].Emojis;
                value.Name = appSettings.CompanyInfoDictionary[key].Name;
            }

            var dateString = now.ToString("dd.MM.yyyy");
            var timeString = now.AddMinutes(-15).ToString("HH:mm");
            await businessLogic.UploadStickerPackAsync(companyDictionary, dateString, timeString);
            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
        }
    }
}
