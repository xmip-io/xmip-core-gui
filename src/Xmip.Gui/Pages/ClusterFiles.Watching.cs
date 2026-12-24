namespace Xmip.Gui.Pages;

public sealed partial class ClusterFiles
{
    // Standalone previews also follow files outside the shared frame.
    private string? _watchedPath;

    private void WatchSource(string? path) => _watchedPath = path;
}
