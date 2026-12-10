using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// What the inspector says beside the canvas, worked out once each time a
// parameter is set: the things beneath the open node, the stages a Party
// faces and their endpoints, and every link with an end inside the open
// node; each by its id once, as the canvas draws it.
public partial class TopologyInspector
{
    // Every node of the snapshot by its id; the first where an id repeats.
    private Dictionary<string, TopologyNode> _nodeById = [with(StringComparer.Ordinal)];

    /// <summary>The topology the view draws.</summary>
    [Parameter]
    public TopologySnapshot Snapshot { get; set; } = TopologySnapshot.Empty("no topology read");

    /// <summary>The publication as its tree, where a node's declaration is read.</summary>
    [Parameter]
    public ScopeIndex Index { get; set; } = ScopeIndex.Empty("nothing read yet");

    /// <summary>What the run was started with, for a node that published none.</summary>
    [Parameter]
    public RunHeader Run { get; set; } = RunHeader.None;

    /// <summary>The selected communication relationship, or null.</summary>
    [Parameter]
    public CommunicationLink? SelectedLink { get; set; }

    /// <summary>Raised with the relationship chosen from the Traffic list.</summary>
    [Parameter]
    public EventCallback<CommunicationLink> OnSelectLink { get; set; }

    /// <summary>The node the topology is open at, or null for infrastructure.</summary>
    [Parameter]
    public TopologyNode? FocusNode { get; set; }

    /// <summary>Where a node leads, written once by the page.</summary>
    [Parameter]
    public Func<TopologyNode, string> Drill { get; set; } = _ => string.Empty;

    /// <summary>The cluster the links out of here carry, where the host holds
    /// more than one (ADR-0052, amendment 2026-09-20); null where it holds
    /// one, and then the links read as they always did.</summary>
    [Parameter]
    public Carry? Cluster { get; set; }

    /// <summary>The surface an action on a Send Port or a Receive Location
    /// drawn here is previewed and taken through.</summary>
    [Parameter, EditorRequired]
    public required IOperatorSurface Surface { get; set; }

    // The Send Ports and Receive Locations selected in the lists, held across
    // the canvas ticking.
    private Selection Picked { get; } = new();

    // What the canvas draws at this level: the open node's children, or every
    // top-level thing where none is open.
    private IReadOnlyList<TopologyNode> Beneath { get; set; } = [];

    // The stages at the far end of the open node's links, each with its
    // endpoints worst first: what a Party talks to, and over what.
    private IReadOnlyList<(TopologyNode Stage, IReadOnlyList<TopologyNode> Endpoints)> Facing
    {
        get;
        set;
    } = [];

    // Every link with an end inside the open node: within it, the ones the
    // canvas draws and the ones within one of its children alike — a path
    // configured between two stages of one node is traffic too — and the
    // ones leaving it, whose other end reads as outside, as the canvas draws
    // it (ADR-0052, amendment 2026-09-25).
    private IReadOnlyList<CommunicationLink> Traffic { get; set; } = [];

    // Every Send Port and Receive Location the lists show now, each an object
    // of its type: what a selection is taken from.
    private IReadOnlyList<IActionable> Listed =>
    [
        .. Beneath.Concat(Facing.SelectMany(stage => stage.Endpoints))
            .Select(Actionable)
            .OfType<ScopeObject>(),
    ];

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _nodeById = Snapshot.Nodes
            .DistinctBy(node => node.Id)
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        Beneath =
        [
            .. Snapshot.Nodes
                .Where(node => node.ParentId == FocusNode?.Id)
                .DistinctBy(node => node.Id)
                .OrderBy(node => node.Label, StringComparer.Ordinal),
        ];
        Facing =
        [
            .. Snapshot.Links
                .Where(link => link.From == FocusNode?.Id || link.To == FocusNode?.Id)
                .Select(link => link.From == FocusNode?.Id ? link.To : link.From)
                .Distinct(StringComparer.Ordinal)
                .Select(id => _nodeById.GetValueOrDefault(id))
                .OfType<TopologyNode>()
                .Select(stage => (stage, WorstFirst(stage))),
        ];
        Traffic =
        [
            .. Snapshot.Links
                .Where(link => Inside(link.From) || Inside(link.To))
                .DistinctBy(link => link.Id),
        ];
    }

    // A thing drawn as an object of a type with actions: an endpoint at the
    // first stage of the message path is a Receive Location, at the last a
    // Send Port, at its node, known by its scope as the runtime keys both
    // (xmip-core-action, SendPortObject), in the mood it was found in;
    // anything else, a Work Process's Subscription among them, is none.
    private static ScopeObject? Actionable(TopologyNode node)
    {
        if (node.Kind != TopologyNodeKind.Endpoint)
        {
            return null;
        }

        string stage = ScopeTree.Stage(node.Scope);
        IReadOnlyList<string> stages = ScopeTree.Stages;

        if (stage.Length == 0 || stages.Count == 0)
        {
            return null;
        }

        ushort type;

        if (string.Equals(stage, stages[0], StringComparison.Ordinal))
        {
            type = ObjectTypeNumber.ReceiveLocation;
        }
        else if (string.Equals(stage, stages[^1], StringComparison.Ordinal))
        {
            type = ObjectTypeNumber.SendPort;
        }
        else
        {
            return null;
        }

        return new ScopeObject(
            type, ScopeTree.NodeScope(node.Scope), node.Scope, English.Mood(node.State));
    }

    // A stage's endpoints by the worst leaf beneath each, in the runtime's
    // worst-first order; an endpoint with nothing published last.
    private TopologyNode[] WorstFirst(TopologyNode stage)
    {
        List<(TopologyNode Endpoint, HealthRecord? Worst)> endpoints =
        [
            .. Snapshot.Nodes
                .Where(node => node.ParentId == stage.Id)
                .DistinctBy(node => node.Id)
                .OrderBy(node => node.Label, StringComparer.Ordinal)
                .Select(node => (node, Index.Worst(node.Scope))),
        ];
        List<HealthRecord> order =
            [.. ScopeTree.WorstFirst(endpoints.Select(item => item.Worst).OfType<HealthRecord>())];

        return
        [
            .. endpoints
                .OrderBy(item => item.Worst is null ? int.MaxValue : order.IndexOf(item.Worst))
                .Select(item => item.Endpoint),
        ];
    }

    // A mood's tooltip: what it means and the evidence beside it, the
    // runtime's words (English.MoodTooltip).
    private static string Tooltip(TopologyNode node) =>
        English.MoodTooltip(node.State, node.Evidence);

    private static string Tooltip(CommunicationLink link) =>
        English.MoodTooltip(link.State, link.Evidence);

    // A link of the Traffic list: its origin, its mood and its relation, each
    // a class the stylesheet paints by.
    private static string TrafficClass(CommunicationLink link) =>
        $"{English.Word(link.Origin)} {MoodClass.Of(link.State)} {English.Word(link.Relation)}";

    // A link's ends as they read from the open node.
    private string Ends(CommunicationLink link) => $"{Within(link.From)} → {Within(link.To)}";

    private bool Inside(string id)
    {
        if (FocusNode is null)
        {
            return true;
        }

        string? current = id;

        while (current is not null)
        {
            if (current == FocusNode.Id)
            {
                return true;
            }

            current = _nodeById.TryGetValue(current, out TopologyNode? node) ? node.ParentId : null;
        }

        return false;
    }

    // A thing as it reads from the open node: the labels between them, the
    // open node by its own name, and anything beyond it as outside.
    private string Within(string id)
    {
        if (!Inside(id))
        {
            return "outside";
        }

        List<string> labels = [];
        string? current = id;

        while (current is not null
            && current != FocusNode?.Id
            && _nodeById.TryGetValue(current, out TopologyNode? node))
        {
            labels.Add(node.Label);
            current = node.ParentId;
        }

        labels.Reverse();
        return labels.Count == 0 ? FocusNode?.Label ?? id : string.Join('/', labels);
    }

    // A node's own declaration wins; a node that published none falls back to
    // what the run started it with, and NodeCapability.Origin says which.
    // Only a node declares — a stage or an endpoint is not something that can.
    private NodeCapability Declared(TopologyNode node)
    {
        if (node.Kind != TopologyNodeKind.Node)
        {
            return NodeCapability.None;
        }

        NodeCapability published = Index.Capability(node.Label);

        return published.Said ? published : Run.Capability(node.Label);
    }

    private string? ScopeOf(string nodeId) =>
        _nodeById.TryGetValue(nodeId, out TopologyNode? node) ? node.Scope : null;

    private string NodeLabel(string id) =>
        _nodeById.TryGetValue(id, out TopologyNode? node) ? node.Label : id;
}
