using System.Collections.Generic;

namespace ProcentosStickersBot.Settings
{
    public class AppSettings
    {
        public ScheduleSettings ScheduleSettings { get; set; }
        
        public ProxySettings ProxySettings { get; set; }

        public TelegramBotSettings TelegramBotSettings { get; set; }

        public BrowserDriverSettings BrowserDriverSettings { get; set; }

        public MoexApiSettings MoexApiSettings { get; set; }

        public StickerPackSettings StickerPackSettings { get; set; }

        public Dictionary<string, CompanyInfo> CompanyInfoDictionary { get; set; }
    }

    public class ScheduleSettings
    {
        public int StartProgramHourTime { get; set; }

        public int StartProgramMinuteTime { get; set; }

        public int MarketOpenHourTime { get; set; }

        public int MarketOpenMinuteTime { get; set; }

        public int MarketCloseHourTime { get; set; }

        public int MarketCloseMinuteTime { get; set; }

        public int TimePeriod { get; set; }
    }

    public class ProxySettings
    {
        public string Host { get; set; }

        public int Port { get; set; }

        public string UserName { get; set; }

        public string Password { get; set; }

        public bool UseProxy { get; set; }
    }

    public class TelegramBotSettings
    {
        public string BotToken { get; set; }

        public int UserId { get; set; }

        public List<string> ChatIdList { get; set; }
    }

    public class BrowserDriverSettings
    {
        public string Path { get; set; }

        public List<string> ArgumentOptions { get; set; }
    }

    public class MoexApiSettings
    {
        public string HistoryDataLink { get; set; }

        public string OnlineDataLink { get; set; }

        public string LinuxTimeZone { get; set; }

        public string WindowsTimeZone { get; set; }
    }

    public class StickerPackSettings
    {
        public string Name { get; set; }

        public string Title { get; set; }

        public string AccessLink { get; set; }

        public string CultureInfo { get; set; }

        public MainStickerSettings MainStickerSettings { get; set; }

        public TemplateStickerSettings TemplateStickerSettings { get; set; }
    }

    public class MainStickerSettings
    {
        public string StickerId { get; set; }

        public string FileId { get; set; }

        public string Emojis { get; set; }
    }

    public class TemplateStickerSettings
    {
        public string TemplateSvgPath { get; set; }

        public string ReadySvgPath { get; set; }

        public string ReadyPngPath { get; set; }

        public string ChartPngPath { get; set; }

        public int ImageWidth { get; set; }

        public int ImageHeight { get; set; }

        public int StickerWidth { get; set; }

        public int StickerHeight { get; set; }

        public int CornerRadius { get; set; }

        public int StartStickerByX { get; set; }

        public int StartStickerByY { get; set; }
    }

    public class CompanyInfo
    {
        public string Name { get; set; }

        public string Emojis { get; set; }
    }
}
