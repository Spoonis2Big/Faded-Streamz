using System.IO;
using FadedStreamz.Core;
using LibVLCSharp.Shared;

namespace FadedStreamz.App;

/// <summary>
/// Records streams to .ts files with libVLC's stream output. Each recording gets its own
/// headless MediaPlayer, so recording never interferes with what is being watched.
/// Start/Stop must be called from the UI thread; the events fire on libVLC's thread.
/// </summary>
public sealed class Recorder(LibVLC libVlc) : IDisposable
{
    private readonly Dictionary<Guid, MediaPlayer> _active = [];

    /// <summary>The stream errored or ended before the recording's end time.</summary>
    public event Action<Guid, string>? Interrupted;

    public void Start(Recording recording)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(recording.FilePath)!);

        // Forward slashes avoid backslash-escaping issues inside libVLC's option syntax.
        var dst = recording.FilePath.Replace('\\', '/');
        var player = new MediaPlayer(libVlc);
        var id = recording.Id;
        player.EncounteredError += (_, _) => Interrupted?.Invoke(id, "The stream could not be opened or stopped responding.");
        player.EndReached += (_, _) => Interrupted?.Invoke(id, "The stream ended early.");

        using var media = new Media(libVlc, new Uri(recording.StreamUrl),
            $":sout=#std{{access=file,mux=ts,dst=\"{dst}\"}}",
            ":sout-all",        // keep every audio and subtitle track
            ":sout-keep",
            ":network-caching=3000");

        _active[id] = player;
        player.Play(media);
    }

    public bool IsActive(Guid id) => _active.ContainsKey(id);

    /// <summary>Stops a recording and waits until the file is closed.</summary>
    public Task StopAsync(Guid id)
    {
        if (!_active.Remove(id, out var player)) return Task.CompletedTask;
        return Task.Run(() =>
        {
            player.Stop(); // flushes and closes the output file
            player.Dispose();
        });
    }

    public void Dispose()
    {
        foreach (var player in _active.Values)
        {
            player.Stop();
            player.Dispose();
        }
        _active.Clear();
    }
}
