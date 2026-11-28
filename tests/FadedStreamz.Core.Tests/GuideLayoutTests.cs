using FadedStreamz.Core;

namespace FadedStreamz.Core.Tests;

public class GuideLayoutTests
{
    private static readonly TimeSpan Utc = TimeSpan.Zero;
    private static DateTimeOffset T(int h, int m) => new(2026, 11, 28, h, m, 0, Utc);

    [Fact]
    public void Around_starts_on_the_previous_half_hour()
    {
        var layout = GuideLayout.Around(new DateTimeOffset(2026, 11, 28, 20, 47, 13, TimeSpan.FromHours(1)),
            TimeSpan.FromHours(4), 5);
        // Same instant as 20:30 +01:00 (holds in any time zone with a whole/half-hour offset).
        Assert.Equal(new DateTimeOffset(2026, 11, 28, 20, 30, 0, TimeSpan.FromHours(1)), layout.Start);
        Assert.Equal(4 * 60 * 5, layout.TotalWidth);
    }

    [Fact]
    public void Blocks_are_positioned_and_clipped_to_the_window()
    {
        var layout = new GuideLayout(T(20, 0), TimeSpan.FromHours(2), 2); // 240 px wide
        var programmes = new[]
        {
            new Programme("c", T(19, 0), T(20, 30), "Started earlier"),  // clipped on the left
            new Programme("c", T(20, 30), T(21, 0), "Now showing"),
            new Programme("c", T(21, 30), T(23, 0), "Runs past the end"), // clipped on the right
            new Programme("c", T(23, 0), T(23, 30), "Outside"),           // dropped
        };

        var blocks = layout.Blocks(programmes, now: T(20, 45));

        Assert.Equal(3, blocks.Count);
        Assert.Equal((0d, 60d), (blocks[0].Left, blocks[0].Width));
        Assert.Equal((60d, 60d), (blocks[1].Left, blocks[1].Width));
        Assert.True(blocks[1].IsNow);
        Assert.False(blocks[0].IsNow);
        Assert.Equal((180d, 60d), (blocks[2].Left, blocks[2].Width));
    }

    [Fact]
    public void Ticks_cover_the_window_at_each_step()
    {
        var layout = new GuideLayout(T(20, 0), TimeSpan.FromHours(2), 5);
        var ticks = layout.Ticks(TimeSpan.FromMinutes(30));
        Assert.Equal(4, ticks.Count);
        Assert.Equal([0d, 150d, 300d, 450d], ticks.Select(t => t.Left));
    }
}
