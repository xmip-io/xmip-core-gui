using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>
/// The configuration file of the cluster a view is on, once for every view
/// that reads or changes one: the file the host associates with that cluster,
/// never the host's delivery default in its place, which may be another
/// cluster's.
/// </summary>
/// <param name="Path">The file, whole.</param>
/// <param name="Delivery">Where its nodes' slices go: the host's delivery
/// where that is of this very file, else none.</param>
internal sealed record ClusterSource(string Path, SliceDelivery? Delivery)
{
    /// <summary>The node this host starts of it; null where it starts
    /// none.</summary>
    public string? Node => Delivery?.Node;

    /// <summary>The file of <paramref name="cluster"/>; null where the host
    /// names none for it.</summary>
    public static ClusterSource? Selected(
        ClusterSurfaces surfaces, string cluster, SliceDelivery? probed)
    {
        if (surfaces.Count == 0)
        {
            return null;
        }

        string path = surfaces.ConfigurationFile(cluster);

        if (path.Length == 0
            || (surfaces.ConfigurationOnly(cluster) && !System.IO.Path.IsPathRooted(path)))
        {
            return null;
        }

        string full = System.IO.Path.GetFullPath(path);
        bool delivered = probed is not null && string.Equals(
            full,
            System.IO.Path.GetFullPath(probed.ClusterPath),
            OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

        return new(full, delivered ? probed : null);
    }
}
