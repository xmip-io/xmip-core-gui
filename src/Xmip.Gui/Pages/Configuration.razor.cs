using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Configuration page's code; the page itself is Configuration.razor.
#pragma warning disable CA1724 // The page's name is its view's word, as every surface says it.
public sealed partial class Configuration
#pragma warning restore CA1724
{
    private IReadOnlyList<HealthRecord> All { get; set; } = [];

    // The publication as its tree, built once per read (ADR-0052, amendment
    // 2026-09-15): every level here is a lookup, put into configuration order.
    private ScopeIndex Index { get; set; } = ScopeIndex.Empty("nothing read yet");

    // Levels that stand open without a click: the cluster, its nodes and the
    // stage beneath each; the System Tests put their nodes under a `node`
    // segment, so one more level than a configured cluster would need.
    private const int OpenDepth = 4;

    // The leaf that explains the cluster's mood: the worst beneath the root.
    private HealthRecord? RootWorst => ScopeTree.Worst(All);

    // What the publisher says each drawn thing is, by its scope: the
    // topology's own kinds (observe::topology), read with the rest of the
    // publication. A row takes its kind from here where the publisher said
    // one, and its place in the topology — a node on it opens there.
    private Dictionary<string, TopologyNode> Drawn { get; set; } = [];

    private HashSet<string> Opens { get; set; } = [];

    protected override void Read()
    {
        Index = Surface.Index();
        All = Index.Health(ScopeTree.Root);
        // The tree keeps the path down to what matched, however deep, so a
        // row a pattern names can still be reached; a row that matched shows
        // everything beneath it, because a node named whole is a node with
        // its own tree.
        Refilter(Index);

        TopologySnapshot topology = Surface.Topology();
        Drawn = topology.Nodes
            .DistinctBy(node => node.Scope, StringComparer.Ordinal)
            .ToDictionary(node => node.Scope, StringComparer.Ordinal);
        Opens =
        [
            with(StringComparer.Ordinal),
            .. topology.Nodes.Select(node => node.ParentId).OfType<string>(),
        ];
    }

    // The same scope on the Topology, where the publisher drew it: opened
    // there when something is beneath it, else its parent opened, so the
    // thing is on the canvas. Nothing where it drew no such thing.
    private string? Topology(string scope, Carry? cluster)
    {
        return !Drawn.TryGetValue(scope, out TopologyNode? node)
            ? null
            : Opens.Contains(node.Id)
                ? ScopeLink.TopologyAt(node.Id, cluster)
                : node.ParentId is { } parent
                    ? ScopeLink.TopologyAt(parent, cluster)
                    : ScopeLink.Topology(cluster);
    }

    // A leaf says its evidence; a fine branch how much is beneath it; a
    // troubled branch where the trouble is and what it says.
    private static string Said(Branch branch, bool troubled)
    {
        if (branch.IsLeaf)
        {
            return branch.Worst.Evidence;
        }

        // A row whose own record is the worst says so rather than naming an
        // empty path to itself.
        string where = branch.Worst.Scope == branch.Scope
            ? "its own"
            : $"worst {Relative(branch.Scope, branch.Worst.Scope)}";

        return troubled
            ? $"{branch.Count} beneath — {where}: {branch.Worst.Evidence}"
            : $"{branch.Count} beneath";
    }

    // Whether a scope is a row of the configuration: beneath an endpoint of a
    // node the run reads — a Location, a Subscription, a Send Port of a node
    // started as xmip-service or on a machine of its own — only what the
    // publisher's topology names, so a test's own verdict beneath a Receive
    // Location (the System Tests' delivery) is no configuration; the Monitor
    // still drills to it. A simulated node's technology beneath its endpoint
    // stays (ADR-0052, amendment 2026-11-11).
    private bool Configured(string scope, string? above) =>
        Drawn.Count == 0
        || above != English.Name(TopologyNodeKind.Endpoint)
        || Drawn.ContainsKey(scope)
        || !Surface.Run().RealNodes.Contains(ScopeTree.Node(scope), StringComparer.Ordinal);

    // The leaf that explains a branch, where the branch is not fine.
    private static string? TroubleBeneath(Branch branch) =>
        branch.State == HealthState.Fine ? null : branch.Worst.Scope;

    private static bool OnTheWay(string scope, string? trouble) =>
        trouble is not null
        && trouble.StartsWith(scope, StringComparison.Ordinal)
        && (trouble.Length == scope.Length || trouble[scope.Length] == '/');

    // A scope as it reads from a scope above it: the segments between them.
    private static string Relative(string from, string scope)
    {
        string[] parts = ScopeTree.Parts(scope);
        int above = Math.Min(ScopeTree.Parts(from).Length, parts.Length);
        return string.Join('/', parts, above, parts.Length - above);
    }

    // What a scope is. What a node declares — its roles — is the node's own
    // statement (ADR-0056); where a node publishes it is observe's to say, not
    // a leaf's name. Then what the publisher's topology says the thing is —
    // cluster, node, stage, endpoint — and beneath an endpoint, the
    // technology. Until 2026-09-25 the kind was read from the depth alone,
    // which a System Tests cluster, its nodes beneath a `node` segment, put one
    // level off: the rollup branch said NODE, the node said SCOPE and the
    // receive stage said RECEIVE LOCATION. Where no topology is published the
    // depth is all there is: the record names cluster, node and the three
    // stages; beneath a stage sits the Location or Work Process and beneath
    // that the technology (ADR-0027).
    private string Kind(string scope, string? above)
    {
        if (NodeCapability.Declared(scope, string.Empty) is not null)
        {
            return "capability";
        }

        if (Drawn.TryGetValue(scope, out TopologyNode? drawn))
        {
            return English.Name(drawn.Kind);
        }

        string beneathEndpoint = English.Name(TopologyNodeKind.Endpoint);

        if (Drawn.Count > 0)
        {
            return above == beneathEndpoint || above == "technology" ? "technology" : "scope";
        }

        string[] parts = ScopeTree.Parts(scope);

        return parts.Length switch
        {
            1 => "cluster",
            2 => "node",
            3 when ScopeTree.Stages.Contains(parts[2]) => "stage",
            3 => "scope",
            4 => ScopeTree.Location(ScopeTree.Stage(scope)) ?? "technology",
            _ => "technology",
        };
    }

    private static int StageOrder(string label)
    {
        IReadOnlyList<string> stages = ScopeTree.Stages;
        for (int index = 0; index < stages.Count; index++)
        {
            if (string.Equals(stages[index], label, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return stages.Count;
    }
}
