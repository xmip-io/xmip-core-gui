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

    private static readonly Stage[] s_stages =
    [
        .. ScopeTree.Stages.Select(word => new Stage(
            English.Stage(word),
            word,
            ScopeTree.CountedAt(word),
            ScopeTree.Location(word) ?? word)),
    ];

    // What each stage of the cluster in view is moving, per second: the one
    // watch every surface keeps between two reads (FigureWatch), never a
    // last value and a delta of the board's own. A drill redraws the same
    // publication and is no interval; another cluster starts over.
    private readonly Dictionary<string, FigureWatch> _watches = [with(StringComparer.Ordinal)];

    private string _watching = string.Empty;

    /// <summary>A stage of the message path, what it counts — the tree's own
    /// (ADR-0027 clause 5), read from ScopeTree, so the card and the figures
    /// cannot name different things — and what a thing configured at it is
    /// called.</summary>
    private sealed record Stage(string Name, string Word, Counted Counted, string Location);

    // A stage card's items, and what they count: each thing of the kind the
    // stage configures, on every node (ADR-0027, amendment 2026-12-09).
    private static string ItemsSaid(Stage stage, string items) =>
        $"{items} — each {stage.Location} configured on every node";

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
                : $"No {Selected.Name.ToLowerInvariant()} configured on any node.";

    /// <inheritdoc />
    protected override void Read()
    {
        Index = Surface.Index();
        Top = Surface.Root();
        Refilter(Index);
        All = Index.Health(ScopeTree.Root);

        // The address says where the drill is. A scope of the cluster being
        // left, or none, is the cluster itself.
        Focus = !string.IsNullOrWhiteSpace(RequestedScope) && Index.Contains(RequestedScope)
            ? RequestedScope
            : Top;

        Nodes = Surface.NodeScopes();
        ByNode = Nodes.ToDictionary(
            node => node,
            node => Index.Health(node),
            StringComparer.Ordinal);
        Purposes = Nodes.ToDictionary(
            node => node,
            node => Surface.Capability(ScopeTree.Node(node)).Purpose(),
            StringComparer.Ordinal);
        ByStage = ScopeTree.Stages.ToDictionary(
            stage => stage,
            stage => (IReadOnlyList<HealthRecord>)
                [.. All.Where(record => ScopeTree.Stage(record.Scope) == stage)],
            StringComparer.Ordinal);
        Watch();
    }

    // A node row's title: its purpose, or no title where nothing is said.
    private string? Purpose(string nodeScope) =>
        Purposes.GetValueOrDefault(nodeScope) is { Length: > 0 } said ? said : null;

    private FigureWatch Watch(Stage stage)
    {
        if (!_watches.TryGetValue(stage.Word, out FigureWatch? watch))
        {
            watch = new FigureWatch();
            _watches[stage.Word] = watch;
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

        foreach (Stage stage in s_stages)
        {
            Watch(stage).See(Surface.Stage(stage.Word), now, Index.Revision);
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
