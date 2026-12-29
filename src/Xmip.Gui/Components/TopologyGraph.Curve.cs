using System.Globalization;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// A line on the canvas: the element id its pulses ride by, and the way it
// takes, which the runtime draws (RuntimeDrawing, section 32), the points
// its figure is written and its still pulses stand at among the answer.
public partial class TopologyGraph
{
    private const string SvgPrefix = "topology-";

    // The line to a primary no client reads or writes yet, by its node.
    private readonly Dictionary<string, string> _idleLines = [with(StringComparer.Ordinal)];

    private Spot StorageOrigin => new(FocusEdge.X, Frame.Bottom);

    // A line's element id, which its pulses ride by: the link's id with
    // every character no id may carry a dash, and the id's hash after it, so
    // two links whose ids differ only there — a Location named with a space
    // and one with a dash — never share a line.
    private static string SvgId(string id)
    {
        return string.Create(SvgPrefix.Length + id.Length + 9, id, static (svg, text) =>
        {
            SvgPrefix.CopyTo(svg);
            ElementId.Write(text, svg[SvgPrefix.Length..]);
            svg[SvgPrefix.Length + text.Length] = '-';

            // A uint in eight hexadecimal digits always fits the eight left.
            _ = Stable(text).TryFormat(svg[^8..], out _, "x8", CultureInfo.InvariantCulture);
        });
    }

    private static uint Stable(ReadOnlySpan<char> value)
    {
        int hash = 17;

        foreach (char character in value)
        {
            hash = unchecked((hash * 31) + character);
        }

        return unchecked((uint)hash);
    }

    // Every line of the map, asked for at once: the shown nodes stand in the
    // way, a Party outside the frame; the open node's edges do not.
    private void Draw(List<RenderedLink> links)
    {
        List<DrawnBox> boxes = [];
        Dictionary<Spot, int> places = [];
        List<DrawnAsk> asked = [];
        List<string> idle = [];

        int At(Spot spot)
        {
            if (!places.TryGetValue(spot, out int place))
            {
                place = boxes.Count;
                places.Add(spot, place);
                TopologyNodeKind? kind = (spot as PlacedNode)?.Node.Kind;
                boxes.Add(new(spot.X, spot.Y, spot.HalfWidth, spot.HalfHeight,
                    Outside: kind == TopologyNodeKind.Party, Crossed: kind is null));
            }

            return place;
        }

        foreach (PlacedNode placed in PlacedNodes)
        {
            _ = At(placed);
        }
        foreach (RenderedLink link in links)
        {
            link.Flows = Flows(link);
            DrawnWay way = link.FromBoundary ? DrawnWay.Down
                : link.StorageAccess || link.Link.Relation == TopologyRelation.CopiesTo
                ? DrawnWay.Straight : DrawnWay.Around;
            asked.Add(new(At(link.From), At(link.To), way, [0.5D, .. link.Flows.Select(Along)]));
        }
        foreach (PlacedNode placed in PlacedNodes.Where(placed => IdlePrimary(placed.Node)))
        {
            asked.Add(new(At(StorageOrigin), At(placed), DrawnWay.Down, []));
            idle.Add(placed.Node.Id);
        }

        _idleLines.Clear();
        if (asked.Count == 0)
        {
            return;
        }
        IReadOnlyList<DrawnLine> drawn = RuntimeLibrary.Rules.Drawing.Lines(boxes, asked);
        for (int index = 0; index < links.Count; index++)
        {
            links[index].Drawn = drawn[index];
        }
        for (int index = 0; index < idle.Count; index++)
        {
            _idleLines.Add(idle[index], drawn[links.Count + index].Path);
        }
    }

    private static (string X, string Y) Middle(RenderedLink link)
    {
        IReadOnlyList<double> half = link.Drawn.Points[0];

        return (Number(half[0]), Number(half[1] - 24D));
    }

    private static string Number(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
