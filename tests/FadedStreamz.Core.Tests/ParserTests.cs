using System.Text;
using FadedStreamz.Core;

namespace FadedStreamz.Core.Tests;

public class M3uParserTests
{
    [Fact]
    public void Parses_attributes_title_and_url()
    {
        var text = """
            #EXTM3U x-tvg-url="http://example.com/epg.xml"
            #EXTINF:-1 tvg-id="news.us" tvg-name="News HD" tvg-logo="http://img/news.png" group-title="News, Weather",News HD
            http://example.com/live/1.ts
            #EXTINF:-1,Plain Channel
            #EXTGRP:Misc
            http://example.com/live/2.m3u8
            """;

        var channels = M3uParser.Parse(text);

        Assert.Equal(2, channels.Count);
        var first = channels[0];
        Assert.Equal("News HD", first.Name);
        Assert.Equal("http://example.com/live/1.ts", first.StreamUrl);
        Assert.Equal("News, Weather", first.Group);
        Assert.Equal("http://img/news.png", first.LogoUrl);
        Assert.Equal("news.us", first.EpgKey);

        Assert.Equal("Plain Channel", channels[1].Name);
        Assert.Equal("Misc", channels[1].Group);
        Assert.Equal("Plain Channel", channels[1].EpgKey);
    }

    [Fact]
    public void Handles_bom_crlf_and_bare_urls()
    {
        var text = "﻿#EXTM3U\r\nhttp://a/1\r\n\r\n";
        var channels = M3uParser.Parse(text);
        Assert.Single(channels);
        Assert.Equal("http://a/1", channels[0].Name);
    }
}

public class XmltvParserTests
{
    [Fact]
    public void Parses_programmes_with_offsets()
    {
        var xml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE tv SYSTEM "xmltv.dtd">
            <tv>
              <channel id="news.us"><display-name>News</display-name></channel>
              <programme start="20261128200000 +0100" stop="20261128210000 +0100" channel="news.us">
                <title lang="en">Evening News</title>
                <desc lang="en">Headlines.</desc>
              </programme>
              <programme start="20261128210000 +0100" stop="20261128220000 +0100" channel="news.us">
                <title>Late Show</title>
              </programme>
            </tv>
            """;

        var programmes = XmltvParser.Parse(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

        Assert.Equal(2, programmes.Count);
        Assert.Equal("Evening News", programmes[0].Title);
        Assert.Equal("Headlines.", programmes[0].Description);
        Assert.Equal(new DateTimeOffset(2026, 11, 28, 19, 0, 0, TimeSpan.Zero), programmes[0].Start.ToUniversalTime());

        var index = new EpgIndex(programmes);
        var channel = new Channel("News", "http://x", TvgId: "NEWS.US");
        var at = new DateTimeOffset(2026, 11, 28, 19, 30, 0, TimeSpan.Zero);
        Assert.Equal("Evening News", index.Now(channel, at)?.Title);
        Assert.Equal("Late Show", index.Next(channel, at)?.Title);
    }

    [Theory]
    [InlineData("20261128203000", 0)]
    [InlineData("20261128203000 -0500", -5)]
    public void ParseTime_reads_offset(string value, int hours)
    {
        var t = XmltvParser.ParseTime(value);
        Assert.NotNull(t);
        Assert.Equal(TimeSpan.FromHours(hours), t!.Value.Offset);
    }
}

public class XtreamAccountTests
{
    [Fact]
    public void Builds_urls_with_escaped_credentials()
    {
        var acct = new XtreamAccount("http://host:8080/", "me", "p&ss");
        Assert.Equal("http://host:8080/get.php?username=me&password=p%26ss&type=m3u_plus&output=ts", acct.PlaylistUrl);
        Assert.Equal("http://host:8080/xmltv.php?username=me&password=p%26ss", acct.GuideUrl);
    }
}
