namespace ProcentosStickersBot.Domain.UseCases;

public interface IAnswerMessage
{
    Task ExecuteAsync(
        long chatId,
        string text,
        CancellationToken cancellationToken);
}
