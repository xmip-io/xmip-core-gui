using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The surface library's cluster fixture across the three views (what the
/// run was started with is the status bar's, <see cref="StatusBarTest"/>):
/// the Configuration tree has one cluster
/// row, heading it, and says of each row what its publisher says it is; the
/// Monitor counts the cluster's nodes; what a node declares is visible where
/// an operator looks at that node; and every level of the topology drills to
/// the same scope in the other two views. The owner, 2026-09-25:
/// *Configuration looks weird, two headers for the cluster*.
/// </summary>
public sealed class ClusterViewsTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_nodes = $"{s_names.Scope}/node";

    /// <summary>The fixture's three nodes as every view lists them: by name.</summary>
    private static readonly string[] s_listed =
        [.. new[] { s_receiver, s_processor, s_sender }.Order(StringComparer.Ordinal)];

    public ClusterViewsTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void TheConfigurationHasOneClusterRowAndItHeadsTheTree()
    {
        IRenderedComponent<Configuration> tree = Render<Configuration>();

        IElement cluster = Assert.Single(
            tree.FindAll(".tree-row"),
            row => row.QuerySelector(".kind")?.TextContent == "cluster");
        Assert.Equal(ScopeLink.Anchor(s_names.Scope), cluster.Id);
        Assert.Empty(tree.FindAll(".tree > .tree-row"));

        // What the row above the tree carried is on the cluster's own row:
        // the way to the worst leaf, and to the topology.
        Assert.Equal(
            ScopeLink.Configuration($"{s_nodes}/{s_sender}/SendPort/tcp/json"),
            cluster.QuerySelector("a.tree-link.problem")?.GetAttribute("href"));
        Assert.Contains(
            cluster.QuerySelectorAll("a.tree-link"),
            link => link.GetAttribute("href") == ScopeLink.TopologyAt("cluster"));
    }

    [Fact]
    public void AConfigurationRowSaysWhatThePublisherSaysItIs()
    {
        // The depth alone read a System Tests cluster one level off: the
        // nodes' rollup branch said node, a node said scope, a stage said
        // receive location. The publisher's topology says what each is.
        IRenderedComponent<Configuration> tree = Render<Configuration>();

        Assert.Equal("scope", KindOf(tree, s_nodes));
        Assert.Equal("node", KindOf(tree, $"{s_nodes}/{s_receiver}"));
        Assert.Equal("stage", KindOf(tree, $"{s_nodes}/{s_receiver}/ReceiveLocation"));
        Assert.Equal("endpoint", KindOf(tree, $"{s_nodes}/{s_receiver}/ReceiveLocation/tcp"));
        Assert.Equal(
            "technology", KindOf(tree, $"{s_nodes}/{s_receiver}/ReceiveLocation/tcp/json"));
    }

    /// <summary>
    /// The Monitor counts the cluster's nodes as its publisher draws them:
    /// three here. It said "1 node(s)" until 2026-09-25, counting the scopes
    /// beneath the root, which over a cluster is the cluster itself.
    /// </summary>
    [Fact]
    public void TheMonitorCountsAndListsTheClustersNodes()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();

        Assert.StartsWith(
            "3 node(s)",
            page.Find("section.cluster .detail").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(
            s_listed,
            page.FindAll("section.nodes .row .scope").Select(scope => scope.TextContent));
    }

    /// <summary>
    /// What a node declares — its roles — reaches the operator where the operator
    /// looks at that node (ADR-0056; ADR-0014, amendment 2026-09-19): in the
    /// run line at the top of every view, on the node in the topology's
    /// inspector, and as a row of its own in the configuration tree, where the
    /// publisher's whole sentence is — including the two kinds this rig does
    /// not model.
    /// </summary>
    [Fact]
    public void ANodesDeclaredCapabilityIsVisibleWhereAnOperatorLooksAtThatNode()
    {
        Address(ScopeLink.TopologyAt($"node/{s_processor}"));
        IElement declared = Render<Topology>().Find(".topology-inspector dd.capability");
        Assert.Equal("work-processing+sending", declared.TextContent.Split('·')[0].Trim());
        Assert.Contains("published by the node", declared.TextContent, StringComparison.Ordinal);
        Assert.Contains(
            "authentication and runtime capability are not modeled",
            declared.GetAttribute("title") ?? string.Empty,
            StringComparison.Ordinal);

        Address(ScopeLink.TopologyAt($"node/{s_receiver}"));
        Assert.Contains(
            "receiving · online",
            Render<Topology>().Find(".topology-inspector dd.capability").TextContent,
            StringComparison.Ordinal);

        // A stage is not something that declares, so nothing is said of one.
        Address(ScopeLink.TopologyAt($"node/{s_receiver}/receive"));
        Assert.Empty(Render<Topology>().FindAll(".topology-inspector dd.capability"));

        // The configuration tree carries the node's own words, whole, at a row
        // of its own beneath the node.
        IRenderedComponent<Configuration> tree = Render<Configuration>();
        IElement row = tree.Find($"#{ScopeLink.Anchor($"{s_nodes}/{s_sender}/capability")}");
        Assert.Equal("capability", row.QuerySelector(".kind")?.TextContent);
        Assert.Equal(
            "declares sending; no Node capability; authentication and runtime capability "
                + "are not modeled",
            row.QuerySelector(".evidence")?.TextContent);
    }

    [Fact]
    public void EveryLevelDrillsToTheSameScopeInTheOtherTwoViews()
    {
        AssertDrill(Render<Topology>(), s_names.Scope);

        Address(ScopeLink.TopologyAt($"node/{s_sender}"));
        AssertDrill(Render<Topology>(), $"{s_nodes}/{s_sender}");

        Address(ScopeLink.TopologyAt($"node/{s_sender}/send"));
        IRenderedComponent<Topology> send = Render<Topology>();
        AssertDrill(send, $"{s_nodes}/{s_sender}/SendPort");

        IElement tcp = send.FindAll(".topology-beneath li").Single(item =>
            item.QuerySelector(".beneath-open")?.TextContent == "tcp");
        Assert.Contains(
            tcp.QuerySelectorAll("a"),
            link => link.GetAttribute("href")
                == ScopeLink.Monitor($"{s_nodes}/{s_sender}/SendPort/tcp"));

        // The scopes the topology drills to are rows of the configuration.
        IRenderedComponent<Configuration> tree = Render<Configuration>();
        Assert.NotNull(tree.Find($"#{ScopeLink.Anchor($"{s_nodes}/{s_sender}/SendPort/tcp")}"));
    }

    private void Address(string uri)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
    }

    // What the Configuration's row of `scope` says it is.
    internal static string KindOf(IRenderedComponent<Configuration> tree, string scope)
    {
        return tree.Find($"#{ScopeLink.Anchor(scope)}").QuerySelector(".kind")?.TextContent
            ?? string.Empty;
    }

    private static void AssertDrill(IRenderedComponent<Topology> page, string scope)
    {
        List<string?> links =
            [.. page.FindAll(".inspect-links a").Select(link => link.GetAttribute("href"))];

        Assert.Equal([ScopeLink.Configuration(scope), ScopeLink.Monitor(scope)], links);
    }
}
