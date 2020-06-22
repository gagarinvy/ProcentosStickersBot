using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Autofac;
using Newtonsoft.Json;
using ProcentosStickersBot.Service;
using ProcentosStickersBot.Service.Extensions;
using ProcentosStickersBot.Service.Schedulle;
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
            var businessLogic = _container.Resolve<ProcentosStickersBotServiceBL>();
            var stickerController = _container.Resolve<StickerController>();

            var tickerList = appSettings.CompanyInfoDictionary.OrderBy(x => x.Value.Name).Select(s => s.Key);

            ProcentosScheduler.IntervalInMinutes(appSettings.ScheduleSettings.StartHourTime,
                appSettings.ScheduleSettings.StartMinuteTime,
                appSettings.ScheduleSettings.PeriodTime,
                async () =>
                {
                    try
                    {
                        await RunStickerPackAsync(businessLogic, appSettings, tickerList);
                    }
                    catch (Exception ex)
                    {
                        foreach (var chatId in appSettings.TelegramBotSettings.ChatIdList)
                        {
                            await stickerController.BotClient
                                .SendTextMessageAsync(chatId, $"Что-то пошло не так :( отключаюсь... Текст ошибки: {ex}")
                                .ConfigureAwait(false);
                        }

                        _logger.Error(ex, "Exception during run sticker pack");
                    }

                });
        }

        private async Task RunStickerPackAsync(ProcentosStickersBotServiceBL businessLogic,
            AppSettings appSettings,
            IEnumerable<string> tickerList)
        {
            var now = DateTimeExtensions.CurrentTimeZoneNow();
            var stopTime = new DateTime(now.Year, now.Month, now.Day, appSettings.ScheduleSettings.StopHourTime, appSettings.ScheduleSettings.StopMinuteTime, 0, 0);
            if (now > stopTime || now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday)
            {
                var newStartTime = new DateTime(now.Year, now.Month, now.DayOfWeek == DayOfWeek.Saturday ? now.Day + 2 : now.Day + 1, appSettings.ScheduleSettings.StartHourTime, appSettings.ScheduleSettings.StartMinuteTime, 0, 0);
                SchedulerService.Timer.Change(newStartTime - now, TimeSpan.FromMinutes(appSettings.ScheduleSettings.PeriodTime));
                return;
            }

            _logger.Information("-----------------------------------------------------");
            _logger.Information("-----------------------------------------------------");
            var companyDictionary = await businessLogic.UpdateStickerPackAsync(tickerList);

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
