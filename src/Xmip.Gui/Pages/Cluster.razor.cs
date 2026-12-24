using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Monitor's state: the publication read as its tree once a round, the
// records by stage and by node, what each node is for and what each stage is
// moving; and a Pause or a Resume taken through the one gate.
public partial class Cluster
{
    /// <summary>How many rows the list draws before it counts the rest.</summary>
    private const int Shown = 200;

    // The two sections whose rows carry Pause or Resume.
    private const string Attention = "attention";
    private const string NodeRows = "nodes";

    private static readonly Counted[] s_quantities =
        [Counted.Streams, Counted.Messages, Counted.Bytes,
            Counted.Retrying, Counted.Failed];

    private static readonly Stage[] s_stages =
    [
        .. ScopeTree.Stages.Select(word => new Stage(
            English.Stage(word),
            word,
            ScopeTree.Location(word) ?? word)),
    ];

    // What each stage of the cluster in view is moving, per second: the one
    // watch every surface keeps between two reads (FigureWatch), never a
    // last value and a delta of the board's own. A drill redraws the same
    // publication and is no interval; another cluster starts over.
    private readonly Dictionary<string, FigureWatch> _watches = [with(StringComparer.Ordinal)];

    private string _watching = string.Empty;
    private ProcessMonitor Lifecycle { get; set; } = ProcessMonitor.Unknown;
    /// <summary>The explicitly chosen history period; no query means no default.</summary>
    [SupplyParameterFromQuery(Name = HistoryQuery)]
    public string? AskedHistoryPeriod { get; set; }

    private string HistoryPeriod => AskedHistoryPeriod ?? string.Empty;

    private readonly ConfiguredTopology _configuration = new();

    private sealed record Stage(string Name, string Word, string Location);

    // A stage card's items, and what they count: each thing of the kind the
    // stage configures, on every node (ADR-0027, amendment 2026-12-09).
    private static string ItemsSaid(Stage stage, string items) =>
        $"{items} — {stage.Name} inventory in the selected cluster; health from live records";

    private static string BytesSaid(Stage stage, Figures figures) =>
        $"Payload bytes at {stage.Name}: {figures.Bytes?.ToString() ?? "not published"}; "
        + "successful payloads, excluding framing and failed attempts; 1 KB = 1,000 B";

    private static string RateSaid(Counted kind, Figures figures) =>
        $"Total: {figures.Of(kind)?.ToString() ?? "not published"} {English.Kind(kind)}; "
        + "activity measured between publications, with the time unit selected automatically";

    // A link from any view, a crumb, a row or the leaf of a Why lands the
    // drill at that scope (ADR-0052 amendment 2026-09-14: links end where the
    // thing is).
    [SupplyParameterFromQuery(Name = "scope")]
    public string? RequestedScope { get; set; }

    // Read once per publication, not once per property access: the index is
    // the publication as its tree, and every question here is a lookup in it
    // (ADR-0052, amendment 2026-09-15).
    private ScopeIndex Index { get; set; } = ScopeIndex.Empty("nothing read yet");

    private IReadOnlyList<HealthRecord> All { get; set; } = [];

    private Dictionary<string, IReadOnlyList<HealthRecord>> ByStage { get; set; } =
        [with(StringComparer.Ordinal)];

    private Dictionary<string, IReadOnlyList<HealthRecord>> ByNode { get; set; } =
        [with(StringComparer.Ordinal)];

    // The nodes by their scopes: what the publisher draws as a node, not the
    // scopes beneath the root, which over a cluster are the cluster itself
    // (the owner, 2026-09-25: a cluster of three said "1 node(s)").
    private IReadOnlyList<string> Nodes { get; set; } = [];

    private IReadOnlyList<string> ShownNodes =>
        [.. Nodes.Where(Filter.Shows)];

    // What each node is for, by its scope, as the surface says it declares —
    // published, else what the run started it with (NodeCapability.Purpose);
    // read once per publication.
    private IReadOnlyDictionary<string, string> Purposes { get; set; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    // Where the drill starts: the scope the publisher publishes at, the
    // cluster, and never the root above it (IOperatorSurface.Root).
    private string Top { get; set; } = ScopeTree.Root;

    private Stage? Selected { get; set; }

    private string Focus { get; set; } = ScopeTree.Root;

    private string? NodeGroup { get; set; }

    // What the last Pause or Resume came to, and the section it was pressed
    // in: said above that section's rows, a refusal in red (ActAnswer).
    // Until 2026-12-09 the answer was dropped, so a press the node refused
    // said nothing (the demo's finding).
    private (string Section, string Said) Answered { get; set; } = (string.Empty, string.Empty);

    private string Heading => Selected is null ? "Needs attention" : Selected.Name;

    private string Subheading =>
        Selected is null ? "everything not fine, worst first" : "every node, worst first";

    private string NothingShown =>
        Filter.Filtering
            ? "Nothing here matches the filter."
            : Selected is null
                ? "Nothing needs attention."
                : "No live records published for this stage.";

    /// <inheritdoc />
    protected override void Read()
    {
        ClusterDisplay display = new(Surface);
        TopologySnapshot topology = display.Topology(_configuration.Read(
            Surfaces.ConfigurationFile(Asked), Surface, Surface.Topology(),
            Surfaces.ConfigurationText(Asked)));
        Index = display.HealthIndex(Surface.Index());
        Top = Surface.Root();
        Refilter(Index);
        All = Index.Health(ScopeTree.Root);

        // The address says where the drill is. A scope of the cluster being
        // left, or none, is the cluster itself.
        Focus = !string.IsNullOrWhiteSpace(RequestedScope) && Index.Contains(RequestedScope)
            ? RequestedScope
            : Top;

        TopologyNode[] configuredNodes = [.. topology.Nodes.Where(node =>
            node.Kind == TopologyNodeKind.Node)];
        Nodes = _configuration.Views is null
            ? [.. Surface.NodeScopes().Where(display.Shows)]
            : [.. configuredNodes.Select(node => node.Scope)];
        NodeGroup = ClusterDisplay.NodeGroup(Top, Nodes);
        ReadLifecycle();
        ByNode = Nodes.ToDictionary(
            node => node,
            node => Index.Health(node),
            StringComparer.Ordinal);
        Purposes = Nodes.ToDictionary(
            node => node,
            node => _configuration.Views is null
                ? Surface.Capability(ScopeTree.Node(node)).Purpose()
                : NodeCapability.Started($"{ScopeTree.Node(node)}="
                    + configuredNodes.First(item => item.Scope == node).Roles).Purpose(),
            StringComparer.Ordinal);
        ByStage = ScopeTree.Stages.ToDictionary(
            stage => stage,
            stage => (IReadOnlyList<HealthRecord>)
                [.. All.Where(record => ScopeTree.Stage(record.Scope) == stage)],
            StringComparer.Ordinal);
        Watch();
    }

    private string Items(Stage stage, IReadOnlyList<HealthRecord> records)
    {
        string kind = stage.Word == "receive" ? "receive-location"
            : stage.Word == "process" ? "work-process" : "send-port";
        if (_configuration.Views?.Of(kind) is { } configured)
        {
            return configured.Entries.Count == 0 ? "none configured"
                : $"{configured.Title} ×{configured.Entries.Count} · {English.Rollup(records)}";
        }

        int locations = Surface.Locations(stage.Word).Count;
        string unplaced = Surface.NoWorkProcessPlaced(stage.Word)
            ? $" · {English.NoWorkProcess}" : string.Empty;
        return locations == 0 ? "configuration not published"
            : $"{stage.Location} ×{locations}{unplaced} · {English.Rollup(records)}";
    }

    // A node row's title: its purpose, or no title where nothing is said.
    private string? Purpose(string nodeScope) =>
        Purposes.GetValueOrDefault(nodeScope) is { Length: > 0 } said ? said : null;

    private FigureWatch Watch(Stage stage) => Watch(stage.Word);

    private FigureWatch Watch(string key)
    {
        if (!_watches.TryGetValue(key, out FigureWatch? watch))
        {
            watch = new FigureWatch();
            _watches[key] = watch;
        }

        return watch;
    }

    // Each stage's figures seen at the clock's now: the host's clock, which a
    // test holds still (TimeProvider).
    private void Watch()
    {
        if (!string.Equals(_watching, Cluster, StringComparison.Ordinal))
        {
            _watches.Clear();
            _watching = Cluster;
        }

        DateTimeOffset now = Clock.GetUtcNow();

        ScopeIndex publication = Surface.Index();
        foreach (Stage stage in s_stages)
        {
            Watch(stage).SeeGroup(stage.Word,
                publication.StageScopes(stage.Word)
                    .Select(scope => Figures.PublishedAt(publication, scope)),
                now, publication.Revision);
        }

        HashSet<string> scopes = [with(StringComparer.Ordinal), .. Nodes, Focus,
            .. Index.Branches(Focus).Select(branch => branch.Scope)];
        foreach (string scope in scopes)
        {
            Watch(scope).SeeScope(publication, scope, now);
        }

        foreach (string key in _watches.Keys.Where(key => !scopes.Contains(key)
            && !s_stages.Any(stage => stage.Word == key)).ToArray())
        {
            _watches.Remove(key);
        }
    }

    private void Select(Stage stage)
    {
        Selected = Selected == stage ? null : stage;
    }

    private string AnswerIn(string section) =>
        Answered.Section == section ? Answered.Said : string.Empty;

    // Through the one gate as the proven caller, which refuses one whose
    // role may not act and audits both (ADR-0009, amendment 2026-10-06).
    private void Control(string section, string scope, ScopeAction action)
    {
        if (ActSaid.Grayed(Surface, Role).Length > 0)
        {
            return;
        }

        ScopeOperation done = new GatedOperator(Surface, Role, Audited)
            .Control(scope, action, Role.Who ?? string.Empty, Role.Caller);
        Answered = (section, ActSaid.Answer(done.Applied, done.Result));
        Read();
    }

    private IReadOnlyList<HealthRecord> InStage(Stage stage) =>
        ByStage.TryGetValue(stage.Word, out IReadOnlyList<HealthRecord>? records)
            ? records
            : [];

    private IReadOnlyList<HealthRecord> OnNode(string node) =>
        ByNode.TryGetValue(node, out IReadOnlyList<HealthRecord>? records) ? records : [];

    // A leaf shows its own evidence, as it does; a node row shows the worst
    // leaf's beneath it, named, not the first record's (ADR-0052 clause 2).
    private static string Evidence(HealthRecord record) =>
        string.IsNullOrEmpty(record.Evidence) ? "—" : record.Evidence;

    // A record's own mood and severity, as the bottom of the drill says them.
    private static string Severity(HealthRecord record) =>
        $"{English.Mood(record.State)} · severity {record.Severity}";

    // A fine node has nothing to explain (Why says nothing for Fine either);
    // until 2026-09-26 its row showed whichever fine leaf stood first, as if
    // it were the reason for something.
    private static string WorstEvidence(IReadOnlyList<HealthRecord> records)
    {
        HealthRecord? worst = ScopeTree.Worst(records);

        return worst is null || worst.State == HealthState.Fine
            || string.IsNullOrEmpty(worst.Evidence)
            ? "—"
            : $"{ScopeTree.Name(worst.Scope)}: {worst.Evidence}";
    }

    // The classes carry the mood and its color's name, and the stylesheet
    // paints the name (ADR-0041): the rollup for a set of leaves, or "none"
    // when nothing is recorded.
    private static string Class(IReadOnlyList<HealthRecord> records) =>
        MoodClass.Of(records);
}
