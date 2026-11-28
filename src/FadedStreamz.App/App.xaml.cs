using System.Windows;

namespace FadedStreamz.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Loads the native libvlc binaries shipped by the VideoLAN.LibVLC.Windows package.
        LibVLCSharp.Shared.Core.Initialize();
        base.OnStartup(e);
    }
}
