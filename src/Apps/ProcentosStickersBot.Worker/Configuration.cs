namespace ProcentosStickersBot.Worker;

using ProcentosStickersBot.UseCases.Infrastructure.Http;
using ProcentosStickersBot.UseCases.Infrastructure.Messenger;
using ProcentosStickersBot.UseCases.Infrastructure.Svg;

public sealed class Configuration
{
    public TelegramBotConfiguration TelegramBot { get; set; } = new();

    public TelegramProxyConfiguration TelegramProxy { get; set; } = new();

    public BrowserConfiguration Browser { get; set; } = new();

    public ScheduleConfiguration Schedule { get; set; } = new();

    public StickerTemplateConfiguration StickerTemplate { get; set; } = new();

    public QuoteProviderConfiguration Moex { get; set; } = new();

    public QuoteProviderConfiguration Binance { get; set; } = new();

    public AlpacaConfiguration Alpaca { get; set; } = new();

    public Dictionary<string, StickerPackConfiguration> StickerPacks { get; set; } = [];
}

public sealed class TelegramBotConfiguration
{
    public string Token { get; set; } = string.Empty;

    // Владелец наборов стикеров
    public long OwnerUserId { get; set; }

    // Чаты, куда уходят сообщения об ошибках
    public List<string> ChatIds { get; set; } = [];
}

public sealed class BrowserConfiguration
{
    // Каталог с chromedriver; пустой -- драйвер найдёт Selenium Manager
    public string DriverDirectory { get; set; } = string.Empty;

    public List<string> Arguments { get; set; } = [];
}

public sealed class ScheduleConfiguration
{
    // Пояс биржи: в нём задано расписание и читаются котировки
    public string TimeZone { get; set; } = "Europe/Moscow";

    public TimeSpan Open { get; set; } = new(10, 0, 0);

    public TimeSpan Close { get; set; } = new(23, 31, 0);

    // Интервал между обновлениями
    public TimeSpan Period { get; set; } = TimeSpan.FromMinutes(15);
}

public sealed class QuoteProviderConfiguration
{
    public HttpClientConfiguration HttpClient { get; set; } = new();
}

public sealed class AlpacaConfiguration
{
    public string KeyId { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public HttpClientConfiguration HttpClient { get; set; } = new();
}

public sealed class StickerPackConfiguration
{
    // Выключенный набор бот не обновляет и не предлагает
    public bool Enabled { get; set; } = true;

    // Короткое имя набора без суффикса _by_<имя бота>
    public string SetName { get; set; } = string.Empty;

    // Источник котировок: Moex, MoexCurrency, Binance или Alpaca
    public string QuoteSource { get; set; } = string.Empty;

    // Стикер, который бот присылает при выборе набора
    public string MainStickerId { get; set; } = string.Empty;

    // Ключ -- тикер компании
    public Dictionary<string, CompanyConfiguration> Companies { get; set; } = [];
}

public sealed class CompanyConfiguration
{
    public string Name { get; set; } = string.Empty;

    public string Emoji { get; set; } = string.Empty;

    public string CurrencySymbol { get; set; } = string.Empty;

    public double Rating { get; set; }

    // Свой источник котировок, если он отличается от источника набора: например, курс валюты в наборе акций
    public string QuoteSource { get; set; } = string.Empty;
}
