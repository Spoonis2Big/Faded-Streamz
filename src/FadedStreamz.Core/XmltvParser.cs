using System.Globalization;
using System.Xml;

namespace FadedStreamz.Core;

/// <summary>Streams programmes out of an XMLTV guide file (these can be hundreds of MB).</summary>
public static class XmltvParser
{
    public static List<Programme> Parse(Stream stream)
    {
        var programmes = new List<Programme>();
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        };

        using var reader = XmlReader.Create(stream, settings);
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.Name != "programme") continue;

            var channel = reader.GetAttribute("channel");
            var start = ParseTime(reader.GetAttribute("start"));
            var stop = ParseTime(reader.GetAttribute("stop"));
            string? title = null, desc = null;

            if (!reader.IsEmptyElement)
            {
                using var sub = reader.ReadSubtree();
                sub.Read(); // positions on <programme>
                while (!sub.EOF)
                {
                    if (sub.NodeType == XmlNodeType.Element && sub.Name == "title" && title is null)
                        title = sub.ReadElementContentAsString(); // advances past </title>
                    else if (sub.NodeType == XmlNodeType.Element && sub.Name == "desc" && desc is null)
                        desc = sub.ReadElementContentAsString();
                    else
                        sub.Read();
                }
            }

            if (channel is null || start is null || stop is null) continue;
            programmes.Add(new Programme(channel, start.Value, stop.Value, title ?? "Untitled", desc));
        }

        return programmes;
    }

    /// <summary>XMLTV times look like "20261128203000 +0100" (offset optional).</summary>
    public static DateTimeOffset? ParseTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 14) return null;

        if (!DateTime.TryParseExact(value[..14], "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var local))
            return null;

        var offset = TimeSpan.Zero;
        var rest = value[14..].Trim();
        if (rest.Length == 5 && (rest[0] == '+' || rest[0] == '-')
            && int.TryParse(rest.AsSpan(1, 2), out var h) && int.TryParse(rest.AsSpan(3, 2), out var m))
        {
            offset = new TimeSpan(h, m, 0);
            if (rest[0] == '-') offset = -offset;
        }

        return new DateTimeOffset(local, offset);
    }
}
