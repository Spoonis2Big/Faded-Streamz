namespace FadedStreamz.Core;

/// <summary>An Xtream Codes login and the URLs derived from it.</summary>
public sealed record XtreamAccount(string Server, string Username, string Password)
{
    private string Base => Server.Trim().TrimEnd('/');
    private string Auth => $"username={Uri.EscapeDataString(Username)}&password={Uri.EscapeDataString(Password)}";
    private string PathAuth => $"{Uri.EscapeDataString(Username)}/{Uri.EscapeDataString(Password)}";

    public string PlaylistUrl => $"{Base}/get.php?{Auth}&type=m3u_plus&output=ts";
    public string GuideUrl => $"{Base}/xmltv.php?{Auth}";

    public string ApiUrl(string action, string? extra = null) => $"{Base}/player_api.php?{Auth}&action={action}{extra}";
    public string MovieUrl(string streamId, string? extension) => $"{Base}/movie/{PathAuth}/{streamId}.{extension ?? "mp4"}";
    public string EpisodeUrl(string episodeId, string? extension) => $"{Base}/series/{PathAuth}/{episodeId}.{extension ?? "mp4"}";

    /// <summary>
    /// Recognises an Xtream playlist/guide/API URL (…/get.php?username=…&amp;password=…) so that
    /// movies and series can be loaded from the same account.
    /// </summary>
    public static bool TryParse(string? url, out XtreamAccount account)
    {
        account = null!;
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return false;

        var path = uri.AbsolutePath;
        var file = path[(path.LastIndexOf('/') + 1)..].ToLowerInvariant();
        if (file is not ("get.php" or "xmltv.php" or "player_api.php")) return false;

        string? user = null, pass = null;
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq < 0) continue;
            var key = Uri.UnescapeDataString(pair[..eq]);
            var value = Uri.UnescapeDataString(pair[(eq + 1)..].Replace('+', ' '));
            if (key.Equals("username", StringComparison.OrdinalIgnoreCase)) user = value;
            else if (key.Equals("password", StringComparison.OrdinalIgnoreCase)) pass = value;
        }
        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass)) return false;

        var server = uri.GetLeftPart(UriPartial.Authority) + path[..path.LastIndexOf('/')];
        account = new XtreamAccount(server, user, pass);
        return true;
    }
}
