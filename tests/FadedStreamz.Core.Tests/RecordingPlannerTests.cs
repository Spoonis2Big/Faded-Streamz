using FadedStreamz.Core;

namespace FadedStreamz.Core.Tests;

public class RecordingPlannerTests
{
    private static DateTimeOffset T(int h, int m) => new(2026, 11, 28, h, m, 0, TimeSpan.Zero);

    private static Recording Rec(RecordingState state, DateTimeOffset start, DateTimeOffset end) =>
        new() { Title = "x", State = state, Start = start, End = end };

    [Fact]
    public void ForProgramme_adds_padding_and_keeps_the_guide_start()
    {
        var r = RecordingPlanner.ForProgramme(new Channel("News", "http://s/1"), new Programme("n", T(20, 0), T(21, 0), "Evening News"));

        Assert.Equal(T(19, 59), r.Start);
        Assert.Equal(T(21, 2), r.End);
        Assert.Equal(T(20, 0), r.ProgrammeStart);
        Assert.Equal(RecordingState.Scheduled, r.State);
        Assert.Equal("http://s/1", r.StreamUrl);
    }

    [Fact]
    public void Due_starts_stops_and_flags_missed_recordings()
    {
        var now = T(20, 30);
        var future = Rec(RecordingState.Scheduled, T(21, 0), T(22, 0));
        var startNow = Rec(RecordingState.Scheduled, T(20, 30), T(21, 0));
        var inProgress = Rec(RecordingState.Scheduled, T(20, 0), T(21, 0));   // app opened mid-programme
        var missed = Rec(RecordingState.Scheduled, T(18, 0), T(19, 0));
        var running = Rec(RecordingState.Recording, T(20, 0), T(21, 0));
        var finished = Rec(RecordingState.Recording, T(19, 0), T(20, 30));
        var done = Rec(RecordingState.Completed, T(18, 0), T(19, 0));

        var due = RecordingPlanner.Due([future, startNow, inProgress, missed, running, finished, done], now);

        Assert.Equal([startNow, inProgress], due.ToStart);
        Assert.Equal([finished], due.ToStop);
        Assert.Equal([missed], due.Missed);
    }

    [Fact]
    public void FileName_is_safe_for_windows_and_vlc()
    {
        var r = new Recording
        {
            Title = "Who's \"Next\": {Part 1/2}",
            ChannelName = "BBC One, HD",
            ProgrammeStart = new DateTimeOffset(2026, 11, 28, 20, 30, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 11, 28))),
        };

        var name = RecordingPlanner.FileName(r);

        Assert.Equal("Who_s _Next__ _Part 1_2_ - BBC One_ HD - 2026-11-28 2030.ts", name);
        Assert.DoesNotContain(name, c => Path.GetInvalidFileNameChars().Contains(c));
    }
}
