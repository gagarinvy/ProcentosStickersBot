namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public static class ReportFailureFactory
{
    public static IReportFailure Create(
        IReadOnlyList<string> chatIds,
        IChat chat)
    {
        return new ReportFailure(
            chatIds: chatIds,
            chat: chat);
    }
}
