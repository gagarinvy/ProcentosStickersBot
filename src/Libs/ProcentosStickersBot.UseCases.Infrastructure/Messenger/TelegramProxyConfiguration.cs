namespace ProcentosStickersBot.UseCases.Infrastructure.Messenger;

public sealed class TelegramProxyConfiguration
{
    public bool UseProxy { get; set; }

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
