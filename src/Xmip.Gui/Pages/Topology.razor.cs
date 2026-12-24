using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Topology page's code; the page itself is Topology.razor.
public sealed partial class Topology
{
    private readonly ConfiguredTopology _memory = new();

    // What the surface published, and what the filter leaves of it. The
    // filter narrows the nodes; a link is drawn only where both of its ends
    // are still there, since a line to something hidden points at nothing.
    private TopologySnapshot Whole { get; set; } =
        TopologySnapshot.Empty("no topology read");

    private TopologySnapshot Snapshot { get; set; } =
        TopologySnapshot.Empty("no topology read");

    /// <summary>The node the address opened, by its id; null where it
    /// opened none.</summary>
    [SupplyParameterFromQuery(Name = ScopeLink.Focus)]
    public string? Opened { get; set; }

    // The publication as its tree, read with the topology: what each node
    // declared it can do is a lookup in it, never a second parse of the file
    // (ADR-0014, amendment 2026-09-19: the model first).
    private ScopeIndex Index { get; set; } = ScopeIndex.Empty("nothing read yet");

    private RunHeader Run { get; set; } = RunHeader.None;

    /// <summary>Whether the pulses move, as the main bar's Visualize Integration
    /// chose; On where no frame hands a choice down.</summary>
    [CascadingParameter]
    public VisualizeIntegration Visualized { get; set; }

    // The node whose components are drawn: the one the address opened, else
    // the one top-level thing there is. On 2026-09-25 the canvas opened on a
    // cluster alone, one box and no line, and the only way down was a click
    // on it and a button in the inspector, which nothing linked to (the
    // owner: *one can't drill down to nodes*). A cluster is opened at once,
    // so its nodes and the traffic between them are what the view shows.
    private string? FocusId { get; set; }

    private CommunicationLink? SelectedLink { get; set; }

    private bool DetailsOpen { get; set; }

    // Kept by the view, so filtering and new publications keep the drawing scale.
    private int Zoom { get; set; }

    private void ZoomBy(int change) =>
        Zoom = Math.Clamp((Zoom == 0 ? 100 : Zoom) + change, 50, 200);

    private void SelectLink(CommunicationLink link)
    {
        SelectedLink = link;
        DetailsOpen = true;
    }

    // What the canvas frames: the open node, but a Party opened is drawn
    // where it stands, beside what it sends to or is delivered by, and said
    // in full in the inspector (ADR-0052, amendment 2026-09-29).
    private string? CanvasId =>
        FocusNode is { Kind: TopologyNodeKind.Party } party ? party.ParentId : FocusId;

    // The snapshot's nodes by their ids, the first where an id repeats, its
    // top-level things, and the ids something is beneath: read once per
    // snapshot, never once per lookup.
    private Dictionary<string, TopologyNode> _nodeById = [with(StringComparer.Ordinal)];

    private HashSet<string> _parents = [with(StringComparer.Ordinal)];

    private IReadOnlyList<TopologyNode> Roots { get; set; } = [];

    private TopologyNode? FocusNode =>
        FocusId is not null && _nodeById.TryGetValue(FocusId, out TopologyNode? node)
            ? node
            : null;

    private IReadOnlyList<TopologyNode> Trail
    {
        get
        {
            List<TopologyNode> trail = [];
            TopologyNode? current = FocusNode;

            while (current is not null)
            {
                trail.Add(current);
                current = current.ParentId is not null
                    && _nodeById.TryGetValue(current.ParentId, out TopologyNode? parent)
                        ? parent
                        : null;
            }

            trail.Reverse();
            return trail;
        }
    }

    /// <summary>What the trail's first step, Topology, says as its
    /// tooltip.</summary>
    public const string TopSaid = "Back to the top of the topology, where the view opens.";

    // The trail's steps beneath the top: the one top-level thing there is is
    // the top itself, so it is no step.
    private IReadOnlyList<TopologyNode> Beneath =>
        Roots.Count == 1 ? [.. Trail.Skip(1)] : Trail;

    // Where a node on the canvas leads: open, where something is beneath it;
    // a leaf ends at the view of its actual configuration (ADR-0052, ruling
    // 4 of 2026-09-14). A Party is configured nowhere Xmip draws; it opens
    // here, its transports and their state in the inspector (amendment
    // 2026-09-29). Written once, for the canvas and the inspector.
    private string Drill(TopologyNode node) =>
        node.Kind == TopologyNodeKind.Party || _parents.Contains(node.Id)
            ? ScopeLink.TopologyAt(node.Id, Carried)
            : ScopeLink.Configuration(node.Scope, Carried);

    protected override void Read()
    {
        ClusterDisplay display = new(Surface);
        Whole = display.Topology(_memory.Read(
            Surfaces.ConfigurationFile(Asked), Surface, Surface.Topology(),
            Surfaces.ConfigurationText(Asked)));
        Index = display.HealthIndex(Surface.Index());
        Refilter(Index);
        Snapshot = Filter.Only(Whole);
        Run = Surface.Run();
        _nodeById = Snapshot.Nodes
            .DistinctBy(node => node.Id, StringComparer.Ordinal)
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        _parents =
        [
            with(StringComparer.Ordinal),
            .. Snapshot.Nodes.Select(node => node.ParentId).OfType<string>(),
        ];
        Roots = [.. Snapshot.Nodes.Where(node => node.ParentId is null)];

        FocusId = Opened is not null && _nodeById.ContainsKey(Opened)
            ? Opened
            : Roots.Count == 1 ? Roots[0].Id : null;

        // The selection is the link's id: taken again from the new snapshot so
        // the inspector shows what passes over it now, and cleared only when
        // the link is gone.
        SelectedLink = SelectedLink is { } selected
            ? Snapshot.Links.FirstOrDefault(link => link.Id == selected.Id)
            : null;
    }
}
