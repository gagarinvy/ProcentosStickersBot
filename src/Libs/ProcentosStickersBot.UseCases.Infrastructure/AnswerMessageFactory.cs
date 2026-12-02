namespace ProcentosStickersBot.UseCases.Infrastructure;

using ProcentosStickersBot.Domain;
using ProcentosStickersBot.Domain.UseCases;
using ProcentosStickersBot.UseCases.Ports;

public static class AnswerMessageFactory
{
    public static IAnswerMessage Create(
        IReadOnlyDictionary<string, StickerPack> packs,
        IChat chat)
    {
        return new AnswerMessage(
            packs: packs,
            chat: chat);
    }
}
