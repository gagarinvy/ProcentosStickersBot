namespace ProcentosStickersBot.Worker;

using ProcentosStickersBot.Domain.UseCases;
using Serilog;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

internal sealed class TelegramUpdatesWorker : BackgroundService
{
    private static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(5);

    private readonly ITelegramBotClient client;
    private readonly IAnswerMessage answerMessage;
    private readonly ILogger logger;

    public TelegramUpdatesWorker(
        ITelegramBotClient client,
        IAnswerMessage answerMessage,
        ILogger logger)
    {
        this.client = client;
        this.answerMessage = answerMessage;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await this.client.ReceiveAsync(
            updateHandler: (_, update, ct) => this.HandleUpdateAsync(update, ct),
            errorHandler: (_, exception, ct) => this.HandleErrorAsync(exception, ct),
            receiverOptions: new ReceiverOptions { AllowedUpdates = [UpdateType.Message] },
            cancellationToken: stoppingToken);
    }

    private async Task HandleUpdateAsync(
        Update update,
        CancellationToken cancellationToken)
    {
        if (update.Message is not { Type: MessageType.Text, Text: { } text } message)
        {
            return;
        }

        await this.answerMessage.ExecuteAsync(
            chatId: message.Chat.Id,
            text: text,
            cancellationToken: cancellationToken);
    }

    private async Task HandleErrorAsync(
        Exception exception,
        CancellationToken cancellationToken)
    {
        this.logger.Error(exception, "Telegram update handling failed");

        // Telegram.Bot повторяет getUpdates сразу после ошибки: без паузы недоступный Telegram даст горячий цикл и поток ошибок в лог
        await Task.Delay(ErrorDelay, cancellationToken);
    }
}
