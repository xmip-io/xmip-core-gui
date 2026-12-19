using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// What the canvas draws, worked out once each time a parameter is set — the
// open node, the things beneath it, where each stands and the lines between
// them — and the words and classes each drawn thing carries.
public partial class TopologyGraph
{
    // The open node itself, where a line ends at it rather than at one of its
    // children: the top of its frame.
    private Spot FocusEdge => new(Frame.Left + (Frame.Width / 2D), Frame.Top);

    // What lies outside the open node, to the right of its frame, halfway
    // down the map.
    private Spot Outside => new(Frame.Left + Frame.Width + 90D,
        (Frame.Top + Frame.Bottom) / 2D, 60D, 30D);

    // The message-path relations the legend names; traffic names no relation.
    private static readonly TopologyRelation[] s_relations =
        [.. Enum.GetValues<TopologyRelation>().Where(one =>
            one != TopologyRelation.Traffic && ClusterDisplay.ShowsRelation(one))];

    // Every node of the snapshot by its id; the first where an id repeats.
    private Dictionary<string, TopologyNode> _nodeById = [with(StringComparer.Ordinal)];

    // A place on the canvas a line may end at: a drawn node, the open node's
    // frame, or the marker for what lies outside it.
    private record Spot(double X, double Y, double HalfWidth = 0D, double HalfHeight = 0D);

    private sealed record PlacedNode(TopologyNode Node, double X, double Y)
        : Spot(X, Y, 56D, 30D);

    private sealed record RenderedLink(
        CommunicationLink Link,
        Spot From,
        Spot To,
        int Index)
    {
        public List<CommunicationLink> Members { get; } = [Link];

        public List<Spot> Route { get; set; } = [];

        public bool SmoothDirect { get; set; }

        public bool SmoothHorizontal { get; set; }

        public List<CurvePart> Curves { get; set; } = [];

        public List<CurveSample> Samples { get; set; } = [];

        public bool StorageAccess { get; init; }

        public bool FromBoundary { get; init; }

        public CommunicationLink Selected { get; set; } = Link;
    }

    // The open node's frame: wide, or narrowed where Parties are drawn so they
    // stand outside it — a Party is not part of what it sends to or is
    // delivered by (ADR-0052, amendment 2026-09-29).
    private sealed record Extent(int Left, int Width, double Top = 8D, double Bottom = 852D);

    /// <summary>The configured and observed topology to draw.</summary>
    [Parameter]
    public TopologySnapshot Snapshot { get; set; } = TopologySnapshot.Empty("no topology read");

    /// <summary>The node whose components are open, or null for infrastructure.</summary>
    [Parameter]
    public string? FocusId { get; set; }

    /// <summary>The node the inspector shows, drawn as selected: a Party the
    /// operator opened, drawn among the things beside it.</summary>
    [Parameter]
    public string? SelectedId { get; set; }

    /// <summary>Whether the operator turned Visualize Integration Off on
    /// the main bar (<see cref="Choices.VisualizeIntegration"/>): the pulses
    /// stand along their lines, and a busy node's highlighted box stays still.</summary>
    [Parameter]
    public bool MotionPaused { get; set; }

    /// <summary>Where a node leads: its drill, written once by the page.</summary>
    [Parameter]
    public Func<TopologyNode, string> Drill { get; set; } = _ => string.Empty;

    /// <summary>Raised with the communication relationship the operator clicked.</summary>
    [Parameter]
    public EventCallback<CommunicationLink> OnSelectLink { get; set; }

    /// <summary>Drawing scale in percent; zero fits the map to its viewport.</summary>
    [Parameter]
    public int Zoom { get; set; } = 100;

    private Extent Frame { get; set; } = new(150, 700);

    private TopologyNode? Focus { get; set; }

    // Open at a node: its children and nothing else. Open at nothing: every
    // top-level thing. In the order the snapshot holds them: where each
    // stands is the layout's, never a sort of the labels.
    private IReadOnlyList<TopologyNode> VisibleNodes { get; set; } = [];

    private List<PlacedNode> PlacedNodes { get; set; } = [];

    private List<RenderedLink> RenderedLinks { get; set; } = [];

    // The legend explains this drawing, not patterns its publisher never uses.
    private IEnumerable<CommunicationPattern> ShownPatterns()
    {
        HashSet<CommunicationPattern> used = [];
        foreach (RenderedLink line in RenderedLinks)
        {
            used.Add(line.Link.Pattern);
        }
        foreach (CommunicationPattern pattern in Enum.GetValues<CommunicationPattern>())
        {
            if (used.Contains(pattern))
            {
                yield return pattern;
            }
        }
    }

    // The band each line and each node was drawn in, by id, kept from one
    // round read to the next: a rate read a little each side of a band's
    // edge keeps the band drawn (Motion.Band), so no pulse starts over and no
    // ring changes its pace.
    private IReadOnlyDictionary<string, int> LinkBands { get; set; } =
        new Dictionary<string, int>(StringComparer.Ordinal);

    private IReadOnlyDictionary<string, int> NodeBands { get; set; } =
        new Dictionary<string, int>(StringComparer.Ordinal);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _nodeById = Snapshot.Nodes
            .DistinctBy(node => node.Id)
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        Focus = FocusId is not null && _nodeById.TryGetValue(FocusId, out TopologyNode? focus)
            ? focus
            : null;
        VisibleNodes = Visible();
        Frame = VisibleNodes.Any(node => node.Kind == TopologyNodeKind.Party)
            ? new Extent(170, 660)
            : new Extent(150, 700);
        PlacedNodes = Placed();
        Frame = Framed();
        PlaceStorage();
        RenderedLinks = Rendered();
        Bounds = Bounded();
        LinkBands = Banded(Snapshot.Links.Select(link => (link.Id, link.Rate)), LinkBands);
        NodeBands = Banded(Snapshot.Nodes.Select(node => (node.Id, node.Activity)), NodeBands);
    }

    // The band of each rate by id, where `before` holds the band each was
    // drawn in last.
    private static Dictionary<string, int> Banded(
        IEnumerable<(string Id, double PerSecond)> rates,
        IReadOnlyDictionary<string, int> before)
    {
        Dictionary<string, int> bands = [with(StringComparer.Ordinal)];

        foreach ((string id, double perSecond) in rates)
        {
            bands[id] = Motion.Band(perSecond, before.GetValueOrDefault(id));
        }

        return bands;
    }

    private int LinkBand(CommunicationLink link) =>
        LinkBands.GetValueOrDefault(link.Id, Motion.Band(link.Rate));

    private int NodeBand(TopologyNode node) =>
        NodeBands.GetValueOrDefault(node.Id, Motion.Band(node.Activity));

    // The topology is always what is configured and what is observed,
    // together: the owner, 2026-09-18, on a switch between the two that the
    // page carried — no need for it. Origin is still said on what is
    // selected; it is never a filter.
    private TopologyNode[] Visible()
    {
        IEnumerable<TopologyNode> nodes = Focus is null
            ? Snapshot.Nodes.Where(node => node.ParentId is null)
            : Snapshot.Nodes.Where(node => node.ParentId == Focus.Id);

        return [.. nodes.DistinctBy(node => node.Id)];
    }

    private List<RenderedLink> Rendered()
    {
        Dictionary<string, PlacedNode> positions =
            PlacedNodes.ToDictionary(item => item.Node.Id, StringComparer.Ordinal);
        List<RenderedLink> links = [];
        Dictionary<(Spot, Spot), RenderedLink> storage = [];

        // Semantic links keep their ids between rounds. Client storage
        // reads and writes share the active store's cluster connection.
        _activeStores.Clear();
        foreach (CommunicationLink link in Snapshot.Links.DistinctBy(each => each.Id))
        {
            Spot? from = Representative(link.From, positions);
            Spot? to = Representative(link.To, positions);

            // Nothing to draw within one drawn thing, and nothing that
            // runs entirely outside the open node.
            if (from is null || to is null || from == to)
            {
                continue;
            }

            bool access = StorageLink(link) && link.Relation != TopologyRelation.CopiesTo;
            bool boundary = false;
            if (access && Focus?.Kind == TopologyNodeKind.Cluster)
            {
                Spot endpoint = link.Relation == TopologyRelation.WritesInto ? to : from;
                if (endpoint is PlacedNode store && IsStore(store.Node))
                {
                    _activeStores.Add(store.Node.Id);
                    from = StorageOrigin;
                    to = store;
                    boundary = true;
                }
            }
            if (access && (storage.TryGetValue((from, to), out RenderedLink? existing)
                || storage.TryGetValue((to, from), out existing)))
            {
                existing.Members.Add(link);
                existing.Selected = ScopeTree.WorstFirst(existing.Members, member =>
                    new HealthRecord(member.Id, member.State, 0, member.Evidence,
                        Snapshot.Observed))[0];
                continue;
            }

            RenderedLink rendered = new(link, from, to, links.Count)
            {
                StorageAccess = access,
                FromBoundary = boundary,
                SmoothDirect = boundary,
            };
            links.Add(rendered);
            if (access)
            {
                storage.Add((from, to), rendered);
            }
        }

        foreach (RenderedLink line in links)
        {
            line.Route = line.FromBoundary
                ? [line.From, StorageEnd(line.To)]
                : Routed(line);
            line.Curves = CurvesFor(line);
            line.Samples = Sampled(line.Curves);
        }
        return links;
    }

    private bool Leaves(RenderedLink link) =>
        link.From == Outside || link.To == Outside;

    // A link between things that are closed is drawn between the drawn
    // ancestors that hold them: node to node while the stages are closed.
    // Open at a node, an end that is the node itself meets its frame, and an
    // end that lies outside it meets the outside marker.
    private Spot? Representative(
        string nodeId,
        IReadOnlyDictionary<string, PlacedNode> positions)
    {
        string? current = nodeId;

        while (current is not null)
        {
            if (positions.TryGetValue(current, out PlacedNode? placed))
            {
                return placed;
            }

            if (current == Focus?.Id)
            {
                return FocusEdge;
            }

            current = _nodeById.TryGetValue(current, out TopologyNode? node)
                ? node.ParentId
                : null;
        }

        return Focus is null ? null : Outside;
    }

    // A line as a reader of the screen hears it: what it is, between what,
    // and what passes over it.
    private string Named(CommunicationLink link) =>
        $"Select {English.Name(link.Pattern)} from {Label(link.From)} to {Label(link.To)}: "
        + English.Traffic(link) + ". " + English.MoodTooltip(link.State, link.Evidence);

    private string Named(RenderedLink link)
    {
        StringBuilder text = new();
        foreach (CommunicationLink member in link.Members)
        {
            if (text.Length > 0)
            {
                text.AppendLine();
            }
            text.Append(Named(member));
        }
        return text.ToString();
    }

    private bool ExternalLink(CommunicationLink link) =>
        (_nodeById.TryGetValue(link.From, out TopologyNode? from)
            && from.Kind == TopologyNodeKind.Party)
        || (_nodeById.TryGetValue(link.To, out TopologyNode? to)
            && to.Kind == TopologyNodeKind.Party);

    private string Label(string id) =>
        _nodeById.TryGetValue(id, out TopologyNode? node) ? node.Label : id;

    private Task Pressed(KeyboardEventArgs key, CommunicationLink link) =>
        key.Key is "Enter" or " " ? OnSelectLink.InvokeAsync(link) : Task.CompletedTask;

    // Its mood, its origin, its pattern and how its ends are related: each a
    // class the stylesheet paints a channel of its own by.
    private bool StorageLink(CommunicationLink link) =>
        link.Relation is TopologyRelation.WritesInto or TopologyRelation.CopiesTo
        || (link.Relation == TopologyRelation.HandsWorkTo
            && _nodeById.TryGetValue(link.From, out TopologyNode? node)
            && IsStore(node));

    private string LinkClass(CommunicationLink link) =>
        $"topology-link {MoodClass.Of(link.State)} {English.Word(link.Origin)} "
        + $"{English.Word(link.Pattern)} {English.Word(link.Relation)}"
        + (StorageLink(link) ? " storage" : "");

    // How fast a node pulses is what moved through it, in the band it was
    // drawn in: a class xmip.css gives its --activity by, never an inline
    // style, which the Operation Web's policy refuses. Band zero, nothing
    // moved, is still.
    private string NodeClass(TopologyNode node) =>
        $"topology-node {English.Word(node.Kind)} {MoodClass.Of(node.State)} "
        + English.Word(node.Origin)
        + (node.HasFailure ? " fault" : "")
        + (NodeBand(node) > 0 ? " active" : "")
        + $" activity-{NodeBand(node)}"
        + (node.Id == SelectedId ? " selected" : "");

    // What a node is — where a Storage node stands, as its box says it — its
    // mood, what the mood means (English.Meaning, the runtime's words) and
    // its evidence, on one line; and a node of the cluster what it is for, by
    // the roles it declares, a role a line beneath (English.Purpose).
    private string Title(TopologyNode node) =>
        (node.Origin == TopologyOrigin.Configured
            ? $"{node.Label}: {English.Kind(node)}, configured; live status unavailable. "
                + node.Evidence
            : $"{node.Label}: {English.Kind(node)}, {English.Mood(node.State)}. "
                + $"{English.Meaning(node.State)} {node.Evidence}".TrimEnd())
        + (node.Kind is TopologyNodeKind.Node or TopologyNodeKind.Party
            ? node.HasLoad ? $" Peak pressure {English.Percent(node.Load)}."
                : " Peak pressure unavailable."
            : string.Empty)
        + (StorageBadge(node) is { } badge ? $" {badge}." : string.Empty)
        + (node.Kind == TopologyNodeKind.Node ? $"\n{English.Purpose(node.Roles)}" : string.Empty);

    private static string Transform(Spot node) =>
        string.Create(CultureInfo.InvariantCulture, $"translate({node.X:0.##} {node.Y:0.##})");

    private static double LoadWidth(TopologyNode node) =>
        84D * Math.Clamp(node.Load, 0D, 1D);
}
