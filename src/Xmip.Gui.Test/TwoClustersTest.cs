using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// One host, two clusters (ADR-0052, amendment 2026-09-20). The amendment of
/// 2026-09-14 left *one page navigating between them* queued; this is that
/// page, on all three views. Rendered over the surface library's two cluster
/// fixtures: the test cluster with its receiving, work processing and sending
/// nodes, and a second cluster with a receiving node and a done sending one.
/// </summary>
public sealed class TwoClustersTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_first = s_names.Name;
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_sender = s_names.WithRole("sending");

    // The two clusters the views read; the test disposes the set, and the
    // set its operators.
    private readonly ClusterSurfaces _surfaces;

    /// <summary>The second cluster's name, as its publication says it.</summary>
    private readonly string _second;

    public TwoClustersTest()
    {
#pragma warning disable CA2000 // ClusterSurfaces disposes the operators it is given.
        _surfaces = ClusterSurfaces.Over([Snapshot("cluster.xmip"), Snapshot("cluster-cl2.xmip")]);
#pragma warning restore CA2000
        _second = _surfaces.Clusters.Single(name => name != s_first);
        Services.AddSingleton(_surfaces);
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _surfaces.Dispose();
    }

    private static SnapshotOperator Snapshot(string fixture)
    {
        return new SnapshotOperator(Path.Combine(AppContext.BaseDirectory, "Fixture", fixture));
    }

    private void Address(string uri)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
    }

    private static string[] Picked(IRenderedComponent<IComponent> page)
    {
        return [.. page.FindAll("a.cluster-pick").Select(pick => pick.TextContent.Trim())];
    }

    private static string Current(IRenderedComponent<IComponent> page)
    {
        return page.Find("a.cluster-pick.current").TextContent.Trim();
    }

    [Fact]
    public void EveryViewSaysWhichClusterItIsOnAndOffersTheOther()
    {
        // The owner has said twice the views are crowded: the chooser is the
        // one line above the filter, and every view carries the same one; the
        // run line it stood on until 2026-11-25 is the status bar's now.
        foreach (IRenderedComponent<IComponent> page in
            (IRenderedComponent<IComponent>[])
                [Render<Cluster>(), Render<Configuration>(), Render<Topology>()])
        {
            Assert.Equal([s_first, _second], Picked(page));
            Assert.Equal(s_first, Current(page));
            Assert.Single(page.FindAll("nav.cluster-chooser"));
        }
    }

    [Fact]
    public void AMonitorRowNamesTheNodeItsRecordIsOnAndNeverTheCluster()
    {
        // Open problem 25, row q: the node column took the first segment,
        // which is the cluster. The node is observe's reading, asked of the
        // runtime, and the cluster's own rollup is on no node.
        IRenderedComponent<Cluster> page = Render<Cluster>();
        Dictionary<string, string> nodeOf = page.FindAll("section.list .row").ToDictionary(
            row => row.QuerySelector(".scope")?.TextContent ?? string.Empty,
            row => row.QuerySelector(".node")?.TextContent ?? string.Empty);

        Assert.Equal(s_sender, nodeOf[$"node/{s_sender}/SendPort/tcp/json"]);
        Assert.Equal(string.Empty, nodeOf["node"]);
        Assert.DoesNotContain(s_first, nodeOf.Values);
    }

    [Fact]
    public void AViewToldAClusterReadsThatClustersPublicationAndNoOther()
    {
        Address($"/configuration?cluster={_second}");
        IRenderedComponent<Configuration> page = Render<Configuration>();

        Assert.Equal(_second, Current(page));

        // The status bar follows the cluster the address names, as the view does.
        IRenderedComponent<StatusBar> bar = Render<StatusBar>();
        Assert.Equal(_second, bar.Find(".status-cluster").TextContent.Trim());
        Assert.Equal(
            $"HeavyPayload · {_second} · nodes {s_receiver}=receiving {s_sender}=sending"
                + $" · Node capabilities {s_receiver}=online · brutal",
            bar.Find(".status-run").TextContent.Trim());

        // The second's tree, and nothing of the first's: two clusters are two
        // scope trees.
        Assert.NotEmpty(
            page.FindAll($"#{ScopeLink.Anchor($"{ScopeTree.Root}{_second}/node/{s_receiver}")}"));
        Assert.Empty(page.FindAll($"#{ScopeLink.Anchor($"{s_names.Scope}/node/{s_receiver}")}"));
    }

    [Fact]
    public void EachViewsChooserKeepsTheViewAndStartsTheDrillOver()
    {
        // A scope of the cluster being left names nothing in the one being
        // entered, so the address carries the cluster and nothing else.
        Address($"/topology?cluster={s_first}");
        IRenderedComponent<Topology> topology = Render<Topology>();

        Assert.Equal(
            $"/topology?cluster={_second}",
            topology.FindAll("a.cluster-pick")[1].GetAttribute("href"));

        Address($"/?scope={Uri.EscapeDataString(s_names.Scope)}&cluster={s_first}");
        IRenderedComponent<Cluster> monitor = Render<Cluster>();

        Assert.Equal(
            $"/?cluster={_second}", monitor.FindAll("a.cluster-pick")[1].GetAttribute("href"));
    }

    [Fact]
    public void ALinkOutOfAViewCarriesTheClusterItWasWrittenOn()
    {
        // The three views lead to one another (ADR-0052, amendment 2026-09-18);
        // a link that dropped the cluster would land on the other cluster's
        // tree at a scope that is not in it.
        string root = $"{ScopeTree.Root}{_second}";
        string leaf = $"{root}/node/{s_sender}/SendPort/tcp/json";
        Address($"/configuration?cluster={_second}");
        IElement row = Render<Configuration>().Find($"#{ScopeLink.Anchor(leaf)}");

        Assert.Equal(
            ScopeLink.Monitor(leaf, _second),
            row.QuerySelector("a.tree-link:not(.problem)")?.GetAttribute("href"));
        Assert.Contains(
            $"cluster={_second}", ScopeLink.Monitor(root, _second), StringComparison.Ordinal);
        Assert.Equal(
            $"configuration?cluster={_second}#s-xmip----{_second}",
            ScopeLink.Configuration(root, _second));
        Assert.Equal($"/topology?cluster={_second}", ScopeLink.Topology(_second));
    }

    [Fact]
    public void AClusterThisHostDoesNotHoldFallsBackToTheFirstRatherThanFailing()
    {
        // A roll that ended leaves a link behind. The answer is the other
        // cluster, never an error page.
        Address($"/configuration?cluster={s_first}{_second}");
        IRenderedComponent<Configuration> page = Render<Configuration>();

        Assert.Equal(s_first, Current(page));
        Assert.NotEmpty(page.FindAll($"#{ScopeLink.Anchor($"{s_names.Scope}/node/{s_receiver}")}"));
    }

    [Fact]
    public void OneClusterCanBeClosedAndKeepsTheAddressesItAlwaysWrote()
    {
        using BunitContext alone = new();
        alone.Services.AddSingleton(_ => ClusterSurfaces.Over(Snapshot("cluster.xmip")));
        alone.Services.AddSingleton(_ =>
            new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        alone.Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        alone.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());

        IRenderedComponent<Configuration> page = alone.Render<Configuration>();

        string node = $"{s_names.Scope}/node/{s_receiver}";
        Assert.Single(page.FindAll("a.cluster-pick"));
        Assert.Single(page.FindAll("button.cluster-close"));
        Assert.Equal(
            ScopeLink.Monitor(node),
            page.Find($"#{ScopeLink.Anchor(node)}")
                .QuerySelector("a.tree-link:not(.problem)")?.GetAttribute("href"));
        Assert.Equal(
            $"configuration#s-xmip----{s_first}", ScopeLink.Configuration(s_names.Scope));
        Assert.Equal("/topology", ScopeLink.Topology());
    }
}
