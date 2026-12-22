using System.Globalization;
using Xmip.Abi.Operate;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// Crop the drawing to what is shown, without moving any native layout position.
// A hidden operation band must not leave an empty header above the message path.
public partial class TopologyGraph
{
    private sealed record DrawingBounds(double Left, double Top, double Width, double Height)
    {
        public string Ratio => (Width / Height).ToString(CultureInfo.InvariantCulture);

        public string ViewBox => string.Create(CultureInfo.InvariantCulture,
            $"{Left:0.##} {Top:0.##} {Width:0.##} {Height:0.##}");
    }

    private int Scale => Zoom == 0 ? 100 : Zoom;

    private DrawingBounds Bounds { get; set; } = new(0D, 0D, 1000D, 860D);

    private readonly HashSet<string> _activeStores = [with(StringComparer.Ordinal)];

    private static bool IsWitness(TopologyNode node) =>
        node.Roles.Split(',').Contains("witness", StringComparer.Ordinal);

    private static bool InStorageRow(TopologyNode node) => IsStore(node) || node.Roles == "witness";

    private static bool IsStore(TopologyNode node) =>
        node.Place is not null || node.Standing.Length > 0
        || node.Roles.Split(',').Contains("storage", StringComparer.Ordinal);

    // Keep storage in native column order. Its row sits below the message
    // nodes regardless of which storage endpoint currently serves clients.
    private void PlaceStorage()
    {
        if (Focus?.Kind != TopologyNodeKind.Cluster)
        {
            return;
        }
        for (int index = 0; index < PlacedNodes.Count; index++)
        {
            PlacedNode placed = PlacedNodes[index];
            if (InStorageRow(placed.Node))
            {
                double y = Math.Clamp(placed.Y, Frame.Bottom + 64D, Frame.Bottom + 96D);
                PlacedNodes[index] = new(placed.Node, placed.X, y);
            }
        }
    }

    // A report can name the primary before the first client link is published.
    private bool IdlePrimary(TopologyNode node) =>
        Focus?.Kind == TopologyNodeKind.Cluster && node.Standing == "Storage, primary"
        && !_activeStores.Contains(node.Id);

    private bool Serving(TopologyNode node) => _activeStores.Contains(node.Id) || IdlePrimary(node);

    private string? StorageBadge(TopologyNode node)
    {
        if (Focus?.Kind == TopologyNodeKind.Cluster && IsWitness(node))
        {
            return "Witness";
        }
        if (Focus?.Kind != TopologyNodeKind.Cluster || !IsStore(node))
        {
            return null;
        }

        // A failed access line remains visible during election. It cannot confirm a role.
        bool unconfirmed = node.Standing == "Storage, finding"
            || (node.Standing.Length == 0 && (node.HasFailure || node.State == HealthState.Done
                || PlacedNodes.Any(other => other.Node.Standing == "Storage, finding")));
        return unconfirmed ? null : Serving(node) ? "Active" : "Passive";
    }

    private Extent Framed()
    {
        double top = double.PositiveInfinity;
        double bottom = double.NegativeInfinity;
        double left = double.PositiveInfinity;
        double right = double.NegativeInfinity;
        foreach (PlacedNode placed in PlacedNodes)
        {
            if (placed.Node.Kind == TopologyNodeKind.Party)
            {
                continue;
            }
            if (Focus?.Kind != TopologyNodeKind.Cluster || !InStorageRow(placed.Node))
            {
                top = Math.Min(top, placed.Y);
                bottom = Math.Max(bottom, placed.Y);
            }
            left = Math.Min(left, placed.X);
            right = Math.Max(right, placed.X);
        }
        bool storageRow = Focus?.Kind == TopologyNodeKind.Cluster && VisibleNodes.Any(InStorageRow);
        return double.IsFinite(top)
            ? new Extent((int)Math.Floor(left - 84D), (int)Math.Ceiling(right - left + 168D),
                top - 72D, bottom + (storageRow ? 46D : 64D))
            : Frame;
    }

    private DrawingBounds Bounded()
    {
        if (PlacedNodes.Count == 0)
        {
            return new(0D, 0D, 1000D, 860D);
        }

        double left = double.PositiveInfinity;
        double top = double.PositiveInfinity;
        double right = double.NegativeInfinity;
        double bottom = double.NegativeInfinity;
        foreach (PlacedNode placed in PlacedNodes)
        {
            left = Math.Min(left, placed.X - 68D);
            top = Math.Min(top, placed.Y - 64D);
            right = Math.Max(right, placed.X + 68D);
            bottom = Math.Max(bottom, placed.Y + 64D);
        }
        if (Focus is not null)
        {
            left = Math.Min(left, Frame.Left - 8D);
            top = Math.Min(top, Frame.Top - 8D);
            right = Math.Max(right, Frame.Left + Frame.Width + 8D);
            bottom = Math.Max(bottom, Frame.Bottom + 8D);
        }
        foreach (RenderedLink link in RenderedLinks)
        {
            foreach (Spot point in link.Route)
            {
                left = Math.Min(left, point.X - 24D);
                right = Math.Max(right, point.X + 24D);
                top = Math.Min(top, point.Y - 24D);
                bottom = Math.Max(bottom, point.Y + 24D);
            }
            if (!Leaves(link))
            {
                continue;
            }
            right = Math.Max(right, Outside.X + 68D);
            top = Math.Min(top, Outside.Y - 64D);
            bottom = Math.Max(bottom, Outside.Y + 64D);
        }
        return new(left, top, right - left, Math.Max(bottom - top, 128D));
    }
}
