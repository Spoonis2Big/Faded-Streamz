using System.Windows.Threading;
using FadedStreamz.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;

namespace FadedStreamz.App;

/// <summary>On-demand playback: seek bar, pause, skip and resume-where-you-left-off.</summary>
public partial class MainViewModel
{
    private static readonly TimeSpan MinResumePoint = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan EndCredits = TimeSpan.FromMinutes(3);

    private readonly DispatcherTimer _positionTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private string? _onDemandUrl;   // set while a movie, episode or recording is playing
    private long _pendingResumeMs;  // applied once libVLC reports Playing
    private bool _updatingPosition;

    /// <summary>True while a movie, episode or recording is playing (seek bar instead of record button).</summary>
    [ObservableProperty] private bool _isOnDemand;
    [ObservableProperty] private bool _isPaused;
    [ObservableProperty] private double _position;     // 0..1
    [ObservableProperty] private string _timeText = "";

    private void InitPlayback()
    {
        _positionTimer.Tick += (_, _) => UpdatePosition();
        _positionTimer.Start();
    }

    /// <summary>Plays a movie, episode or recording file, resuming where it was last stopped.</summary>
    private void PlayOnDemand(string url, string title)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            Status = $"“{title}” has an invalid address.";
            return;
        }

        BeforeMediaChange(url);
        _settings.WatchPositions.TryGetValue(url, out _pendingResumeMs);

        using var media = new Media(_libVlc, uri, ":network-caching=3000");
        Player.Play(media);

        SelectedChannel = null;
        PlayingChannel = new ChannelItem(new Channel(title, url));
        IsLibraryVisible = false;
        IsRecordingsVisible = false;
        IsGuideVisible = false;
        Status = _pendingResumeMs > 0 ? $"Resuming “{title}” at {Format(TimeSpan.FromMilliseconds(_pendingResumeMs))}." : $"Playing “{title}”.";
    }

    /// <summary>Remembers the resume point of whatever on-demand item was playing, then switches mode.</summary>
    private void BeforeMediaChange(string? onDemandUrl)
    {
        if (_onDemandUrl is not null)
        {
            var length = Player.Length;
            var time = Player.Time;
            if (length > 0 && time > MinResumePoint.TotalMilliseconds && time < length - EndCredits.TotalMilliseconds)
                _settings.WatchPositions[_onDemandUrl] = time;
            else if (length > 0)
                _settings.WatchPositions.Remove(_onDemandUrl); // finished (or barely started)
            _settings.Save();
        }

        _onDemandUrl = onDemandUrl;
        _pendingResumeMs = 0;
        IsOnDemand = onDemandUrl is not null;
        IsPaused = false;
        Position = 0;
        TimeText = "";
    }

    /// <summary>libVLC thread: restore volume and jump to the resume point.</summary>
    private void OnPlayerPlaying()
    {
        Player.Volume = Volume;
        var resume = Interlocked.Exchange(ref _pendingResumeMs, 0);
        if (resume > 0) Player.Time = resume;
    }

    private void UpdatePosition()
    {
        if (!IsOnDemand) return;
        var length = Player.Length;
        if (length <= 0) return;

        _updatingPosition = true;
        Position = Math.Clamp(Player.Position, 0, 1);
        _updatingPosition = false;
        TimeText = $"{Format(TimeSpan.FromMilliseconds(Math.Max(0, Player.Time)))} / {Format(TimeSpan.FromMilliseconds(length))}";
    }

    partial void OnPositionChanged(double value)
    {
        if (_updatingPosition || !IsOnDemand || !Player.IsSeekable) return;
        Player.Position = (float)value; // the user dragged or clicked the seek bar
    }

    [RelayCommand]
    private void TogglePause()
    {
        if (!IsOnDemand) return;
        Player.SetPause(!IsPaused);
    }

    /// <summary>Skips forward or back (← / → in the player).</summary>
    public void SeekBy(int seconds)
    {
        if (!IsOnDemand || !Player.IsSeekable || Player.Length <= 0) return;
        Player.Time = Math.Clamp(Player.Time + seconds * 1000L, 0, Player.Length - 1000);
        UpdatePosition();
    }

    [RelayCommand] private void SkipBack() => SeekBy(-10);
    [RelayCommand] private void SkipForward() => SeekBy(30);

    private static string Format(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
}
