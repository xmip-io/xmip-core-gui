using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Surface;

/// <summary>The whole Monitor's worst recorded condition, independent of its view filter.</summary>
public sealed record MonitorIndicator(string Cluster, string Mood, string Color)
{
    /// <summary>Read Monitor's health tree, excluding operation-only nodes.</summary>
    public static MonitorIndicator Read(IOperatorSurface surface, string cluster)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ClusterDisplay display = new(surface);
        HealthRecord? worst = display.HealthIndex(surface.Index()).Worst(ScopeTree.Root);
        return worst is null
            ? new(cluster, "no health recorded", "none")
            : new(cluster, English.Mood(worst.State), English.Color(worst.State));
    }
}
