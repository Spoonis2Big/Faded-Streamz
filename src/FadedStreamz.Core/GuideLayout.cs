namespace FadedStreamz.Core;

/// <summary>A programme positioned on the guide's time axis (pixels from the layout start).</summary>
public sealed record GuideBlock(Programme Programme, double Left, double Width, bool IsNow)
{
    public string Title => Programme.Title;
    public string TimeText => $"{Programme.Start.LocalDateTime:t} – {Programme.Stop.LocalDateTime:t}";
}

/// <summary>A label on the guide's time ruler.</summary>
public sealed record TimeTick(double Left, string Label);

/// <summary>Maps time to horizontal pixels for the TV guide grid.</summary>
public sealed record GuideLayout(DateTimeOffset Start, TimeSpan Span, double PixelsPerMinute)
{
    public DateTimeOffset End => Start + Span;
    public double TotalWidth => Span.TotalMinutes * PixelsPerMinute;

    public double X(DateTimeOffset time) => (time - Start).TotalMinutes * PixelsPerMinute;

    /// <summary>A layout that starts on the half hour before <paramref name="now"/> (local time).</summary>
    public static GuideLayout Around(DateTimeOffset now, TimeSpan span, double pixelsPerMinute)
    {
        var local = now.ToLocalTime();
        var start = new DateTimeOffset(local.Year, local.Month, local.Day, local.Hour, local.Minute / 30 * 30, 0, local.Offset);
        return new GuideLayout(start, span, pixelsPerMinute);
    }

    /// <summary>Positions the programmes that fall inside this layout, clipped to its edges.</summary>
    public List<GuideBlock> Blocks(IEnumerable<Programme> programmes, DateTimeOffset now)
    {
        var blocks = new List<GuideBlock>();
        foreach (var p in programmes)
        {
            if (p.Stop <= Start || p.Start >= End || p.Stop <= p.Start) continue;

            var left = X(p.Start < Start ? Start : p.Start);
            var right = X(p.Stop > End ? End : p.Stop);
            if (right - left < 1) continue;

            blocks.Add(new GuideBlock(p, left, right - left, p.IsAiringAt(now)));
        }
        return blocks;
    }

    public List<TimeTick> Ticks(TimeSpan step)
    {
        var ticks = new List<TimeTick>();
        for (var t = Start; t < End; t += step)
        {
            var local = t.LocalDateTime;
            // Note: "t" only means short time when it is the whole format string, so format day and time separately.
            var label = local.Hour == 0 && local.Minute == 0 ? $"{local:ddd} {local:t}" : local.ToString("t");
            ticks.Add(new TimeTick(X(t), label));
        }
        return ticks;
    }
}
