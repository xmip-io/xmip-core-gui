using Xmip.Abi.Operate;

namespace Xmip.Gui.Components;

// Route lines through the space between the native node columns. External
// grids leave below a box before crossing their bank, rather than crossing
// the neighboring machine's box.
public partial class TopologyGraph
{
    private List<Spot> Routed(RenderedLink link)
    {
        Spot from = link.From;
        Spot to = link.To;
        bool fromParty = from is PlacedNode { Node.Kind: TopologyNodeKind.Party };
        bool toParty = to is PlacedNode { Node.Kind: TopologyNodeKind.Party };
        if (!link.StorageAccess && link.Link.Relation != TopologyRelation.CopiesTo
            && ClearChannel(from, to))
        {
            link.SmoothDirect = true;
            bool horizontal = fromParty || toParty || Math.Abs(to.X - from.X) >= 128D;
            link.SmoothHorizontal = horizontal;
            return [Edge(from, horizontal ? new(to.X, from.Y) : new(from.X, to.Y)),
                Edge(to, horizontal ? new(from.X, to.Y) : new(to.X, from.Y))];
        }
        List<Spot> route = [from];
        if (link.StorageAccess || link.Link.Relation == TopologyRelation.CopiesTo)
        {
            route.Add(to);
        }
        else if (fromParty)
        {
            double rail = from.X <= to.X
                ? PlacedNodes.Where(node => node.Node.Kind == TopologyNodeKind.Party
                    && node.X < to.X).Select(node => node.X).DefaultIfEmpty(from.X).Max() + 76D
                : PlacedNodes.Where(node => node.Node.Kind == TopologyNodeKind.Party
                    && node.X > to.X).Select(node => node.X).DefaultIfEmpty(from.X).Min() - 76D;
            route.AddRange([new(from.X, from.Y + 42D), new(rail, from.Y + 42D),
                new(rail, to.Y), to]);
        }
        else if (toParty)
        {
            double rail = from.X <= to.X
                ? PlacedNodes.Where(node => node.Node.Kind == TopologyNodeKind.Party
                    && node.X > from.X).Select(node => node.X).DefaultIfEmpty(to.X).Min() - 76D
                : PlacedNodes.Where(node => node.Node.Kind == TopologyNodeKind.Party
                    && node.X < from.X).Select(node => node.X).DefaultIfEmpty(to.X).Max() + 76D;
            route.AddRange([new(rail, from.Y), new(rail, to.Y + 42D),
                new(to.X, to.Y + 42D), to]);
        }
        else
        {
            double direction = to.X >= from.X ? 1D : -1D;
            double middle = Math.Abs(to.X - from.X) < 144D
                ? Math.Max(from.X, to.X) + 84D : (from.X + to.X) / 2D;
            PlacedNode[] across = [.. PlacedNodes.Where(node => node != from && node != to
                && node.Node.Kind != TopologyNodeKind.Party
                && node.X > Math.Min(from.X, to.X) + 64D
                && node.X < Math.Max(from.X, to.X) - 64D
                && node.Y >= Math.Min(from.Y, to.Y) - 30D
                && node.Y <= Math.Max(from.Y, to.Y) + 30D)];
            if (across.Length > 0)
            {
                double below = across.Max(node => node.Y) + 44D;
                route.AddRange([new(from.X + (direction * 76D), from.Y),
                    new(from.X + (direction * 76D), below),
                    new(to.X - (direction * 76D), below),
                    new(to.X - (direction * 76D), to.Y), to]);
            }
            else
            {
                route.AddRange([new(middle, from.Y), new(middle, to.Y), to]);
            }
        }
        for (int index = route.Count - 1; index > 0; index--)
        {
            if (route[index].X == route[index - 1].X && route[index].Y == route[index - 1].Y)
            {
                route.RemoveAt(index);
            }
        }
        if (route.Count > 1)
        {
            route[0] = Edge(from, route[1]);
            route[^1] = Edge(to, route[^2]);
        }
        return route;
    }

    private bool ClearChannel(Spot from, Spot to) => !PlacedNodes.Any(node =>
        node != from && node != to
        && node.X + node.HalfWidth + 4D > Math.Min(from.X, to.X)
        && node.X - node.HalfWidth - 4D < Math.Max(from.X, to.X)
        && node.Y + node.HalfHeight + 4D > Math.Min(from.Y, to.Y)
        && node.Y - node.HalfHeight - 4D < Math.Max(from.Y, to.Y));
}
