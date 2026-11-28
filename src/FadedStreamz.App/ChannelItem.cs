using FadedStreamz.Core;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FadedStreamz.App;

/// <summary>A channel as shown in the list, with its live guide info.</summary>
public partial class ChannelItem(Channel channel) : ObservableObject
{
    public Channel Channel { get; } = channel;
    public string Name => Channel.Name;
    public string StreamUrl => Channel.StreamUrl;
    public string? Group => Channel.Group;
    public string? LogoUrl => Channel.LogoUrl;

    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private string? _nowTitle;
    [ObservableProperty] private string? _nowTime;
    [ObservableProperty] private string? _nowDescription;
    [ObservableProperty] private string? _nextTitle;
    [ObservableProperty] private double _progress;

    private EpgIndex _guide = EpgIndex.Empty;
    private GuideLayout? _layout;
    private Func<Channel, Programme, bool>? _isScheduled;
    private IReadOnlyList<GuideBlockItem>? _blocks;

    /// <summary>
    /// This channel's row in the guide grid. Built lazily, so only rows the guide
    /// actually scrolls into view pay the cost.
    /// </summary>
    public IReadOnlyList<GuideBlockItem> GuideBlocks => _blocks ??= _layout is null
        ? []
        : _layout.Blocks(_guide.For(Channel), DateTimeOffset.Now)
            .Select(b => new GuideBlockItem(this, b, _isScheduled?.Invoke(Channel, b.Programme) ?? false))
            .ToList();

    public void SetGuideLayout(EpgIndex guide, GuideLayout layout, Func<Channel, Programme, bool>? isScheduled)
    {
        _guide = guide;
        _layout = layout;
        _isScheduled = isScheduled;
        _blocks = null;
        OnPropertyChanged(nameof(GuideBlocks));
    }

    public void UpdateGuide(EpgIndex guide, DateTimeOffset now)
    {
        var current = guide.Now(Channel, now);
        var next = guide.Next(Channel, now);

        NowTitle = current?.Title;
        NowDescription = current?.Description;
        NowTime = current is null ? null : $"{current.Start.LocalDateTime:t} – {current.Stop.LocalDateTime:t}";
        NextTitle = next is null ? null : $"Next: {next.Start.LocalDateTime:t}  {next.Title}";
        Progress = current is null ? 0
            : Math.Clamp((now - current.Start) / (current.Stop - current.Start) * 100, 0, 100);
    }
}

/// <summary>A programme cell in the guide grid, tied to the channel row it belongs to.</summary>
public sealed record GuideBlockItem(ChannelItem Channel, GuideBlock Block, bool IsScheduled)
{
    public string Title => Block.Title;
    public string TimeText => Block.TimeText;
    public string? Description => Block.Programme.Description;
    public double Left => Block.Left;
    public double Width => Block.Width;
    public bool IsNow => Block.IsNow;
}
