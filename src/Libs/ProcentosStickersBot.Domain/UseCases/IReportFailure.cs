namespace ProcentosStickersBot.Domain.UseCases;

public interface IReportFailure
{
    Task ExecuteAsync(
        string message,
        CancellationToken cancellationToken);
}
