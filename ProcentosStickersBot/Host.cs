using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Autofac;
using Newtonsoft.Json;
using ProcentosStickersBot.Model;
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
        private bool _isDisposed;
        private bool _isInitialized;
        private IContainer _container;

        private int _tradingPackCheckCount = 3;

        private readonly ILogger _logger;
        private readonly Startup _startup;
        private readonly Random _random = new Random();
        private readonly int _randomTickerListLength = 3;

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

            await UpdateStickerPacksAsync(appSettings.StickerPackSettings.Keys);

            var now = DateTime.UtcNow.ToCurrentTimeZone();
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
                        var packInfoDict = appSettings.StickerPackSettings.ToDictionary(k => k.Key,
                            v => GetRandomStringListFromArray(v.Value.CompanyInfoDictionary.Select(s => s.Key).ToList(), _randomTickerListLength));
                        
                        await RunStickerPacksAsync(packInfoDict, appSettings.ScheduleSettings);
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

        private async Task RunStickerPacksAsync(Dictionary<string, List<string>> packInfoDict, ScheduleSettings settings)
        {
            var now = DateTime.UtcNow.ToCurrentTimeZone();
            var stopTime = new DateTime(now.Year, now.Month, now.Day, settings.MarketCloseHourTime, settings.MarketCloseMinuteTime, 0, 0);
            var isNeedReset = now > stopTime;

            var packKeyListForUpdate = new List<string>();
            if (!isNeedReset)
            {
                var businessLogic = _container.Resolve<ProcentosStickersBotServiceBl>();

                foreach (var packInfo in packInfoDict)
                {
                    foreach (var tickerToCheck in packInfo.Value)
                    {
                        var isTradingDay = await businessLogic.IsTradingDayAsync(packInfo.Key, tickerToCheck);

                        if (!isTradingDay)
                        {
                            continue;
                        }

                        packKeyListForUpdate.Add(packInfo.Key);
                        break;
                    }
                }
            }

            if (!packKeyListForUpdate.Any() && _tradingPackCheckCount > 0)
            {
                --_tradingPackCheckCount;
                return;
            }

            if (isNeedReset || !packKeyListForUpdate.Any())
            {
                _tradingPackCheckCount = 3;

                var newStartTime = new DateTime(now.Year, now.Month, now.Day, settings.MarketOpenHourTime, settings.MarketOpenMinuteTime, 0, 0);
                if (now.Hour > newStartTime.Hour)
                {
                    newStartTime = newStartTime.AddDays(1);
                }

                SchedulerService.Timer.Change(newStartTime - now, TimeSpan.FromMinutes(settings.TimePeriod));
                return;
            }

            await UpdateStickerPacksAsync(packKeyListForUpdate);
        }

        private async Task UpdateStickerPacksAsync(IReadOnlyCollection<string> packKeyList)
        {
            var businessLogic = _container.Resolve<ProcentosStickersBotServiceBl>();

            var updateInfo = new Dictionary<string, Dictionary<string, Company>>();
            foreach (var packKey in packKeyList)
            {
                var companyDictionary = await businessLogic.UpdateStickerPackAsync(packKey);
                updateInfo.Add(packKey, companyDictionary);
            }

            foreach (var packKey in packKeyList)
            {
                await businessLogic.DeleteStickerPackAsync(packKey);
                await businessLogic.UploadStickerPackAsync(packKey, updateInfo[packKey]);
            }
        }

        private List<string> GetRandomStringListFromArray(IReadOnlyList<string> array, int count)
        {
            var notMatched = new List<string> { "RUB=X", "EURRUB=X", "CNYRUB=X", "CHFRUB=X", "GBPRUB=X" };
            var answer = new List<string>();

            while (count > 0)
            {
                var index = _random.Next(array.Count);

                if (answer.Contains(array[index]) || notMatched.Contains(array[index]))
                {
                    continue;
                }

                answer.Add(array[index]);
                --count;
            }

            return answer;
        }
    }
}
