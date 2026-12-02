namespace ProcentosStickersBot.Domain;

public sealed record StickerPack(
    string Key,
    string SetName,
    string MainStickerId,
    string QuoteSourceKey,
    IReadOnlyList<Company> Companies);
