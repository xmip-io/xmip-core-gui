using Xmip.Surface;

namespace Xmip.Gui.Surface;

// Reports read the selected configuration, independently of the host's default delivery.
internal sealed record ReportSource(string Path, string? Node)
{
    public static ReportSource? Selected(
        ClusterSurfaces surfaces, string cluster, SliceDelivery? fallback)
    {
        if (surfaces.Count == 0)
        {
            return null;
        }

        string path = surfaces.ConfigurationFile(cluster);
        if (surfaces.ConfigurationOnly(cluster) && !System.IO.Path.IsPathRooted(path))
        {
            return null;
        }

        if (path.Length == 0)
        {
            return null;
        }

        string full = System.IO.Path.GetFullPath(path);
        bool configured = fallback is not null && string.Equals(full,
            System.IO.Path.GetFullPath(fallback.ClusterPath), OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        return new(full, configured ? fallback?.Node : null);
    }

}
