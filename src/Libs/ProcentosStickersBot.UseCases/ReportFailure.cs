namespace ProcentosStickersBot.UseCases;

using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public sealed class ReportFailure : IReportFailure
{
    private readonly IReadOnlyList<string> chatIds;
    private readonly IChat chat;

    public ReportFailure(
        IReadOnlyList<string> chatIds,
        IChat chat)
    {
        this.chatIds = chatIds;
        this.chat = chat;
    }

    public async Task ExecuteAsync(
        string message,
        CancellationToken cancellationToken)
    {
        foreach (var chatId in this.chatIds)
        {
            await this.chat.SendTextAsync(
                chatId: chatId,
                text: $"Что-то пошло не так :( Текст ошибки: {message}",
                cancellationToken: cancellationToken);
        }
    }
}
