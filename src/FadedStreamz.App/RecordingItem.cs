using FadedStreamz.Core;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FadedStreamz.App;

/// <summary>A row on the Recordings page.</summary>
public partial class RecordingItem(Recording model) : ObservableObject
{
    public Recording Model { get; } = model;
    public string Title => Model.Title;
    public string ChannelName => Model.ChannelName;
    public string TimeText =>
        $"{Model.Start.LocalDateTime:ddd d MMM}, {Model.Start.LocalDateTime:t} – {Model.End.LocalDateTime:t}";

    [ObservableProperty] private string? _sizeText;

    public void NotifyTimesChanged() => OnPropertyChanged(nameof(TimeText));

    public RecordingState State
    {
        get => Model.State;
        set
        {
            if (Model.State == value) return;
            Model.State = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StateText));
            OnPropertyChanged(nameof(IsScheduled));
            OnPropertyChanged(nameof(IsRecording));
            OnPropertyChanged(nameof(IsCompleted));
            OnPropertyChanged(nameof(IsFinished));
        }
    }

    public string? Error
    {
        get => Model.Error;
        set { Model.Error = value; OnPropertyChanged(); }
    }

    public string StateText => State switch
    {
        RecordingState.Scheduled => "Scheduled",
        RecordingState.Recording => "● Recording",
        RecordingState.Completed => "Recorded",
        RecordingState.Failed => "Failed",
        RecordingState.Missed => "Missed",
        _ => "Cancelled",
    };

    public bool IsScheduled => State == RecordingState.Scheduled;
    public bool IsRecording => State == RecordingState.Recording;
    public bool IsCompleted => State == RecordingState.Completed;
    public bool IsFinished => !Model.IsActive;

    /// <summary>Recording now first, then upcoming (soonest first), then finished (newest first).</summary>
    public static int Compare(RecordingItem a, RecordingItem b)
    {
        static int Group(RecordingItem r) => r.State switch { RecordingState.Recording => 0, RecordingState.Scheduled => 1, _ => 2 };
        var byGroup = Group(a).CompareTo(Group(b));
        if (byGroup != 0) return byGroup;
        return Group(a) == 2 ? b.Model.Start.CompareTo(a.Model.Start) : a.Model.Start.CompareTo(b.Model.Start);
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.0} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):0} MB",
        _ => $"{bytes / 1024.0:0} KB",
    };
}
