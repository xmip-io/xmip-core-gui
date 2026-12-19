using Xmip.Abi.Operate;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// Where each drawn thing stands on the canvas: where the runtime laid it out
// beneath the open node (TopologySnapshot.PlacesAt; observe::topology::layout,
// the one rule, by role and the order of [storage] nodes), scaled from the
// unit square into the view box. Nothing here works a place out: until
// 2026-11-13 the canvas set nodes in a ring, or in columns by how few links
// from where the streams enter reached each, sorted by label (the owner,
// 2026-11-12: "We got to straighten out the map. It has to focus on roles").
public partial class TopologyGraph
{
    // The unit square on the canvas. Across, from the TX-Parties, which send
    // into the cluster, at the left edge, to the RX-Parties, which it delivers
    // to, at the right, each outside the open node's frame; down, from below
    // the frame's label to above the row of things laid out nowhere. The
    // native positions retain their order. The spans adapt to the distances
    // between adjacent boxes rather than imposing a fixed canvas height.
    private const double Left = 78D;
    private const double Right = 922D;
    private const double Top = 110D;
    private const double Bottom = 760D;

    // Where a visible thing the layout gave no place stands: in a row along
    // the bottom of the frame, in the order the snapshot holds them —
    // deterministic, and never by a label.
    private double Unplaced => Top + VerticalSpan + 55D;

    private double VerticalSpan { get; set; } = Bottom - Top;

    private double HorizontalSpan { get; set; } = Right - Left;

    // Each visible thing where it stands; worked out once the visible things
    // and the frame are.
    private List<PlacedNode> Placed()
    {
        Dictionary<string, TopologyPlace> places = Snapshot.PlacesAt(Focus?.Id)
            .DistinctBy(place => place.Id)
            .ToDictionary(place => place.Id, StringComparer.Ordinal);
        List<TopologyPlace> shownPlaces = [];
        foreach (TopologyNode shown in VisibleNodes)
        {
            if (places.TryGetValue(shown.Id, out TopologyPlace? native))
            {
                shownPlaces.Add(native);
            }
        }
        VerticalSpan = 220D;
        HorizontalSpan = Right - Left;
        foreach (IGrouping<(TopologyBand, TopologyColumn), TopologyPlace> group in
            shownPlaces.GroupBy(place => (place.Band, place.Column)))
        {
            HorizontalSpan = Math.Max(HorizontalSpan,
                Spacing(group.Select(place => place.X), 144D));
            foreach (IGrouping<double, TopologyPlace> column in group.GroupBy(place => place.X))
            {
                VerticalSpan = Math.Max(VerticalSpan,
                    Spacing(column.Select(place => place.Y), 84D));
            }
        }
        int unplaced = VisibleNodes.Count(node => !places.ContainsKey(node.Id));
        int next = 0;
        List<PlacedNode> placed = [];

        foreach (TopologyNode node in VisibleNodes)
        {
            placed.Add(places.TryGetValue(node.Id, out TopologyPlace? place)
                ? Scaled(node, place, HorizontalSpan, VerticalSpan)
                : Fallback(node, next++, unplaced));
        }

        return placed;
    }

    // A place in the unit square, x left to right and y top to bottom, on the
    // canvas.
    private static PlacedNode Scaled(
        TopologyNode node, TopologyPlace place, double across, double down)
    {
        return new PlacedNode(
            node,
            Left + (Math.Clamp(place.X, 0D, 1D) * across),
            Top + (Math.Clamp(place.Y, 0D, 1D) * down));
    }

    // Scale native coordinates so adjacent boxes retain their readable size.
    private static double Spacing(IEnumerable<double> coordinates, double room)
    {
        double[] ordered = [.. coordinates.Where(double.IsFinite).Distinct().Order()];
        double span = 0D;
        for (int index = 1; index < ordered.Length; index++)
        {
            span = Math.Max(span, room / (ordered[index] - ordered[index - 1]));
        }
        return span;
    }

    // The `index`th of `count` things laid out nowhere, spread across the
    // frame's bottom row.
    private PlacedNode Fallback(TopologyNode node, int index, int count)
    {
        return new PlacedNode(
            node, Frame.Left + (Frame.Width * (index + 0.5D) / count), Unplaced);
    }
}
