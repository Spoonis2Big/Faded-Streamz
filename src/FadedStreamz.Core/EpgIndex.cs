namespace FadedStreamz.Core;

/// <summary>Fast lookup of guide data per channel.</summary>
public sealed class EpgIndex
{
    private readonly Dictionary<string, List<Programme>> _byChannel;

    public static EpgIndex Empty { get; } = new([]);

    public EpgIndex(IEnumerable<Programme> programmes)
    {
        _byChannel = programmes
            .GroupBy(p => p.ChannelId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.Start).ToList(), StringComparer.OrdinalIgnoreCase);
    }

    public int ChannelCount => _byChannel.Count;

    public IReadOnlyList<Programme> For(Channel channel) =>
        _byChannel.TryGetValue(channel.EpgKey, out var list) ? list : [];

    public Programme? Now(Channel channel, DateTimeOffset time) =>
        For(channel).FirstOrDefault(p => p.IsAiringAt(time));

    public Programme? Next(Channel channel, DateTimeOffset time) =>
        For(channel).FirstOrDefault(p => p.Start > time);
}
