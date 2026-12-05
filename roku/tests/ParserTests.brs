' Off-device tests for the shared BrightScript code (playlist parsing, Xtream URLs and responses).
' Run with "npm test": it runs this file in the brs interpreter together with components/lib.

sub Main()
    m.failures = 0
    m.passes = 0

    testM3uBasics()
    testM3uQuotedCommaAndGroups()
    testClassifyAndHls()
    testUrlEncoding()
    testXtreamAccountUrls()
    testXtreamTryParse()
    testXtreamLogin()
    testXtreamLiveChannels()

    if m.failures = 0 then
        print "ALL PASSED (" + m.passes.ToStr() + " checks)"
    else
        print m.failures.ToStr() + " FAILED, " + m.passes.ToStr() + " passed"
    end if
end sub

sub check(name as String, actual as Dynamic, expected as Dynamic)
    if type(actual) = type(expected) or (GetInterface(actual, "ifString") <> invalid and GetInterface(expected, "ifString") <> invalid) then
        if actual = expected then
            m.passes = m.passes + 1
            return
        end if
    end if
    m.failures = m.failures + 1
    print "FAIL " + name + ": expected [" + FormatJson(expected) + "] got [" + FormatJson(actual) + "]"
end sub

sub testM3uBasics()
    text = Chr(65279) + "#EXTM3U" + Chr(13) + Chr(10)
    text = text + "#EXTINF:-1 tvg-id=" + Chr(34) + "news.us" + Chr(34) + " tvg-name=" + Chr(34) + "News HD" + Chr(34)
    text = text + " tvg-logo=" + Chr(34) + "http://img/news.png" + Chr(34) + " group-title=" + Chr(34) + "News" + Chr(34) + ",News Channel" + Chr(13) + Chr(10)
    text = text + "http://host/live/u/p/1.ts" + Chr(10) + Chr(10)
    text = text + "#EXTINF:-1,Bare" + Chr(10) + "http://host/bare.m3u8" + Chr(10)
    text = text + "http://host/no-info" + Chr(10)

    channels = fsParseM3u(text)
    check("m3u count", channels.Count(), 3)
    check("m3u name", channels[0].name, "News Channel")
    check("m3u tvgId", channels[0].tvgId, "news.us")
    check("m3u tvgName", channels[0].tvgName, "News HD")
    check("m3u logo", channels[0].logo, "http://img/news.png")
    check("m3u group", channels[0].group, "News")
    check("m3u url", channels[0].url, "http://host/live/u/p/1.ts")
    check("m3u bare name", channels[1].name, "Bare")
    check("m3u bare group", channels[1].group, "")
    check("m3u no-info name is url", channels[2].name, "http://host/no-info")
end sub

sub testM3uQuotedCommaAndGroups()
    q = Chr(34)
    text = "#EXTM3U" + Chr(10)
    text = text + "#EXTINF:-1 TVG-NAME=" + q + "Fallback, Name" + q + " group-title=" + q + "A, B" + q + "," + Chr(10)
    text = text + "#EXTGRP:Ignored because group-title wins" + Chr(10) + "http://x/1" + Chr(10)
    text = text + "#EXTINF:-1 tvg-id = " + q + "spaced" + q + ",Grouped" + Chr(10) + "#EXTGRP: Sports " + Chr(10) + "http://x/2" + Chr(10)

    channels = fsParseM3u(text)
    check("quoted comma: name falls back to tvg-name", channels[0].name, "Fallback, Name")
    check("quoted comma: group", channels[0].group, "A, B")
    check("spaces around = in attribute", channels[1].tvgId, "spaced")
    check("#EXTGRP group", channels[1].group, "Sports")
end sub

sub testClassifyAndHls()
    check("classify live", fsClassifyUrl("http://h:8080/live/u/p/1.ts"), "live")
    check("classify movie", fsClassifyUrl("http://h/movie/u/p/2.mkv"), "movie")
    check("classify series", fsClassifyUrl("http://h/SERIES/u/p/3.mp4"), "series")
    check("classify ignores query", fsClassifyUrl("http://h/live.php?x=/movie/"), "live")

    check("ts to hls", fsPreferHls("http://h/live/u/p/1.ts"), "http://h/live/u/p/1.m3u8")
    check("ts to hls keeps query", fsPreferHls("http://h/live/u/p/1.ts?token=a"), "http://h/live/u/p/1.m3u8?token=a")
    check("non-xtream ts untouched", fsPreferHls("http://h/stream/1.ts"), "http://h/stream/1.ts")

    check("format hls", fsStreamFormat("http://h/a.m3u8?x=1"), "hls")
    check("format mp4", fsStreamFormat("http://h/a.MP4"), "mp4")
    check("format dash", fsStreamFormat("http://h/a.mpd"), "dash")
    check("format default", fsStreamFormat("http://h/12345"), "hls")
end sub

sub testUrlEncoding()
    check("encode", fsUrlEncode("a b&c=d/é"), "a%20b%26c%3Dd%2F%C3%A9")
    check("encode unreserved", fsUrlEncode("Az09-._~"), "Az09-._~")
    check("decode", fsUrlDecode("a%20b+c%26%C3%A9"), "a b c&é")
    check("decode bad escape", fsUrlDecode("100%zz"), "100%zz")
end sub

sub testXtreamAccountUrls()
    account = fsXtreamAccount(" example.com:8080/ ", "user name", "p&ss")
    check("base gets http", account.base, "http://example.com:8080")
    check("api url", fsXtreamApiUrl(account, "get_live_streams"), "http://example.com:8080/player_api.php?username=user%20name&password=p%26ss&action=get_live_streams")
    check("live url", fsXtreamLiveUrl(account, "42"), "http://example.com:8080/live/user%20name/p%26ss/42.m3u8")
    check("movie url", fsXtreamMovieUrl(account, "7", "mkv"), "http://example.com:8080/movie/user%20name/p%26ss/7.mkv")
    check("movie url default ext", fsXtreamMovieUrl(account, "7", ""), "http://example.com:8080/movie/user%20name/p%26ss/7.mp4")
end sub

sub testXtreamTryParse()
    account = fsXtreamTryParse("http://example.com:8080/get.php?username=demo&password=s%40cret&type=m3u_plus&output=ts")
    check("tryparse ok", account <> invalid, true)
    if account <> invalid then
        check("tryparse base", account.base, "http://example.com:8080")
        check("tryparse user", account.username, "demo")
        check("tryparse password", account.password, "s@cret")
    end if

    sub_ = fsXtreamTryParse("https://h.example/panel/xmltv.php?USERNAME=a&Password=b")
    check("tryparse subfolder", sub_ <> invalid, true)
    if sub_ <> invalid then check("tryparse subfolder base", sub_.base, "https://h.example/panel")

    check("tryparse plain m3u", fsXtreamTryParse("http://h/list.m3u") = invalid, true)
    check("tryparse missing password", fsXtreamTryParse("http://h/get.php?username=a") = invalid, true)
    check("tryparse not http", fsXtreamTryParse("ftp://h/get.php?username=a&password=b") = invalid, true)
end sub

sub testXtreamLogin()
    check("login ok", fsXtreamLoginProblem(ParseJson("{""user_info"":{""auth"":1,""status"":""Active""}}")), "")
    check("login bad", fsXtreamLoginProblem(ParseJson("{""user_info"":{""auth"":0}}")), "Login failed: check the username and password.")
    check("login expired", fsXtreamLoginProblem(ParseJson("{""user_info"":{""auth"":""1"",""status"":""Expired""}}")), "The account is expired.")
    check("login not xtream", Left(fsXtreamLoginProblem(ParseJson("[]")), 22), "The server didn't answ")
end sub

sub testXtreamLiveChannels()
    categories = ParseJson("[{""category_id"":""2"",""category_name"":""Sports""},{""category_id"":1,""category_name"":""News""},{""category_name"":""no id""}]")
    streams = ParseJson("[" + "{""stream_id"":10,""name"":""News 1"",""category_id"":""1"",""stream_icon"":""http://i/n1.png"",""epg_channel_id"":""n1""}," + "{""stream_id"":""11"",""name"":"""",""category_id"":2,""stream_icon"":""null""}," + "{""stream_id"":12,""name"":""Loose"",""category_id"":""99""}," + "{""name"":""no id""}" + "]")
    account = fsXtreamAccount("http://h", "u", "p")

    check("categories parsed", fsXtreamCategories(categories).Count(), 2)
    channels = fsXtreamLiveChannels(streams, categories, account)
    check("live count", channels.Count(), 3)
    check("ordered by category: first is Sports", channels[0].group, "Sports")
    check("untitled", channels[0].name, "Untitled")
    check("bad logo dropped", channels[0].logo, "")
    check("numeric category id matches", channels[1].group, "News")
    check("live url", channels[1].url, "http://h/live/u/p/10.m3u8")
    check("logo", channels[1].logo, "http://i/n1.png")
    check("epg id", channels[1].tvgId, "n1")
    check("unknown category last", channels[2].name, "Loose")
    check("unknown category group", channels[2].group, "")
end sub
