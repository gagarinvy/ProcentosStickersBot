using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Autofac;
using AutofacSerilogIntegration;
using Microsoft.Extensions.Configuration;
using MihaZupan;
using ProcentosStickersBot.Service;
using ProcentosStickersBot.Service.Extensions;
using ProcentosStickersBot.Settings;
using Serilog;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace ProcentosStickersBot
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration.GetSection("Logging"))
                .WriteTo.File("log-.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();

            AppSettings = new AppSettings();
            configuration.Bind(AppSettings);
        }

        public ILogger Logger { get; }

        public AppSettings AppSettings { get; }

        public async Task<IContainer> ConfigureServicesAsync(ContainerBuilder containerBuilder)
        {
            containerBuilder.RegisterLogger(Logger);

            containerBuilder.RegisterInstance(AppSettings);

            var (botClient, botUser) = await AddTelegramBotClientAsync();

            containerBuilder
                .Register(provider => new StickerController(botClient, botUser, AppSettings.StickerPackSettings.MainStickerSettings.StickerId, AppSettings.TelegramBotSettings.UserId, AppSettings.StickerPackSettings.AccessUri))
                .SingleInstance();

            containerBuilder
                .Register(provider => new BrowserDriverController(AppSettings.BrowserDriverSettings.Path,
                    AppSettings.BrowserDriverSettings.ArgumentOptions))
                .SingleInstance();

            containerBuilder
                .Register(provider => new DrawController(AppSettings.StickerPackSettings.TemplateStickerSettings))
                .SingleInstance();

            var currentTimeZone = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? AppSettings.MoexApiSettings.WindowsTimeZone
                : AppSettings.MoexApiSettings.LinuxTimeZone;

            DateTimeExtensions.CurrentTimeZone = currentTimeZone;

            containerBuilder
                .Register(provider => new CompanyController(AppSettings.MoexApiSettings.HistoryDataUri,
                    AppSettings.MoexApiSettings.OnlineDataUri,
                    AppSettings.StickerPackSettings.CultureInfo,
                    AppSettings.MoexApiSettings.Username,
                    AppSettings.MoexApiSettings.Password))
                .SingleInstance();

            containerBuilder
                .Register(provider => new ProcentosStickersBotServiceBL(provider.Resolve<StickerController>(),
                    provider.Resolve<BrowserDriverController>(),
                    provider.Resolve<DrawController>(),
                    provider.Resolve<CompanyController>(),
                    AppSettings.StickerPackSettings,
                    provider.Resolve<ILogger>()))
                .SingleInstance();

            return containerBuilder.Build();
        }

        protected virtual async Task<(TelegramBotClient, User)> AddTelegramBotClientAsync()
        {
            TelegramBotClient botClient;
            if (AppSettings.ProxySettings.UseProxy)
            {
                var proxy = new HttpToSocks5Proxy(AppSettings.ProxySettings.Host, AppSettings.ProxySettings.Port, AppSettings.ProxySettings.UserName, AppSettings.ProxySettings.Password);
                botClient = new TelegramBotClient(AppSettings.TelegramBotSettings.BotToken, proxy);
            }
            else
            {
                botClient = new TelegramBotClient(AppSettings.TelegramBotSettings.BotToken);
            }

            var botUser = await botClient
                .GetMeAsync()
                .ConfigureAwait(false);

            return (botClient, botUser);
        }
    }
}
