using Xmip.Surface;

namespace Xmip.Gui.Hosting;

/// <summary>Shared publishers, with an independent loaded selection per browser session.</summary>
public sealed class ClusterSources(ClusterSurfaces sources) : IDisposable
{
    /// <summary>A session may load and close views without changing another browser.</summary>
    public ClusterSurfaces Session() => sources.Session();

    /// <inheritdoc />
    public void Dispose()
    {
        sources.Dispose();
        GC.SuppressFinalize(this);
    }
}
