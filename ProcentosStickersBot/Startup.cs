using System.Linq;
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
                .Register(provider => new StickerController(botClient, 
                    botUser, 
                    AppSettings.TelegramBotSettings.UserId, 
                    AppSettings.StickerPackSettings.ToDictionary(k => k.Key, v => (v.Value.MainStickerSettings.StickerId, v.Value.AccessUri))))
                .SingleInstance();

            containerBuilder
                .Register(provider => new BrowserDriverController(AppSettings.BrowserDriverSettings.Path,
                    AppSettings.BrowserDriverSettings.ArgumentOptions))
                .SingleInstance();

            containerBuilder
                .Register(provider => new DrawController(AppSettings.TemplateStickerSettings))
                .SingleInstance();

            var currentTimeZone = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? AppSettings.ServiceSettings.WindowsTimeZone
                : AppSettings.ServiceSettings.LinuxTimeZone;

            DateTimeExtensions.CurrentTimeZone = currentTimeZone;

            containerBuilder
                .Register(provider => new ApiController(AppSettings.ApiSettings.ToDictionary(k => k.Key, v => v.Value)))
                .SingleInstance();

            containerBuilder
                .Register(provider => new CompanyController(AppSettings.ServiceSettings.CultureInfo,
                    provider.Resolve<ApiController>()))
                .SingleInstance();

            containerBuilder
                .Register(provider => new ProcentosStickersBotServiceBl(provider.Resolve<StickerController>(),
                    provider.Resolve<BrowserDriverController>(),
                    provider.Resolve<DrawController>(),
                    provider.Resolve<CompanyController>(),
                    AppSettings.TemplateStickerSettings,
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
