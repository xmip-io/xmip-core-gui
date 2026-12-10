using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// What the owner sees of a node the run reads, his words of 2026-11-10 held
/// (ADR-0052, amendment 2026-11-11): the Work Process card says no Work
/// Process is placed while the process stage holds Subscriptions alone; a
/// kind reads by its title, Receive Location, in the drill's crumbs and in
/// the Configuration view (ADR-0027, amendment 2026-12-09), where undrawn a
/// name reads as the kind it is of, the kinds in the runtime's order; every
/// row the Monitor lists says from and to; and a test's own verdict beneath
/// a Receive Location is no configuration.
/// </summary>
public sealed class ServedWordsTest : BunitContext
{
    private static readonly TestCluster Names = TestCluster.Read();
    private static readonly string Processor = Names.WithRole("work-processing");
    private static readonly string Node = $"{Names.Scope}/node/{Processor}";
    private readonly TestFolder folder = new("served");

    public ServedWordsTest()
    {
        string path = folder.Inside("served.xmip");
        File.WriteAllText(path, $$"""
            node = "{{Names.Scope}}"

            [run]
            cluster = "{{Names.Name}}"
            tests = ["Carried"]
            nodes = ["{{Processor}}"]
            real = ["{{Processor}}"]

            [[records]]
            scope = "{{Node}}/ReceiveLocation/In"
            state = "fine"

            [[records]]
            scope = "{{Node}}/ReceiveLocation/In/delivery"
            state = "stressed"
            severity = 60
            evidence = "a document no Subscription takes was dropped"

            [[records]]
            scope = "{{Node}}/Subscription/onward"
            state = "fine"

            [[subscriptions]]
            node = "{{Node}}"
            name = "onward"
            send_ports = ["Out"]

            [topology]
            observed_unix_nanos = 5

            [[topology.nodes]]
            id = "node/{{Processor}}"
            kind = "node"
            scope = "{{Node}}"

            [[topology.nodes]]
            id = "node/{{Processor}}/receive/In"
            parent = "node/{{Processor}}/receive"
            kind = "endpoint"
            scope = "{{Node}}/ReceiveLocation/In"

            [[topology.links]]
            id = "in"
            from = "node/{{Processor}}/receive/In"
            to = "node/{{Processor}}/process/onward"
            """);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(path)));
        Services.AddSingleton(new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void TheWorkProcessCardSaysNoneIsPlacedBesideTheSubscriptionsItCounts()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();
        string middle = page.FindAll("section.stages .stage .items")[1].TextContent;

        Assert.StartsWith(
            $"Subscription ×1 · {English.NoWorkProcess} · ", middle, StringComparison.Ordinal);
    }

    [Fact]
    public void AKindReadsAsItsTitleInTheCrumbsAndTheConfiguration()
    {
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo(ScopeLink.Monitor($"{Node}/ReceiveLocation"));
        IRenderedComponent<Cluster> page = Render<Cluster>();

        Assert.Equal(
            "Receive Location",
            page.FindAll("nav.crumbs a.crumb-btn")[^1].TextContent);

        IRenderedComponent<Configuration> tree = Render<Configuration>();
        List<string> labels =
        [
            .. tree.FindAll(".tree-row .label").Select(label => label.TextContent),
        ];
        Assert.Contains("Receive Location", labels);
        Assert.Contains("Subscription", labels);
        Assert.DoesNotContain("ReceiveLocation", labels);
        Assert.DoesNotContain("delivery", labels);
    }

    [Fact]
    public void UndrawnARowReadsAsTheKindItIsOfInTheOrderTheRuntimeHoldsTheKinds()
    {
        string path = folder.Inside("undrawn.xmip");
        File.WriteAllText(path, $$"""
            node = "{{Names.Scope}}"

            [[records]]
            scope = "{{Node}}/WorkProcess/Assembly"
            state = "fine"

            [[records]]
            scope = "{{Node}}/ReceiveLocation/Returns"
            state = "fine"

            [[records]]
            scope = "{{Node}}/ReceivePort/Orders/ReceiveLocation/In"
            state = "fine"
            """);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(path)));
        IRenderedComponent<Configuration> tree = Render<Configuration>();

        string[] named =
        [
            "ReceivePort/Orders",
            "WorkProcess/Assembly",
            "ReceiveLocation/Returns",
            "ReceivePort/Orders/ReceiveLocation/In",
        ];
        Assert.Equal(
            ["Receive Port", "Work Process", "Receive Location", "Receive Location"],
            named.Select(scope => ClusterViewsTest.KindOf(tree, $"{Node}/{scope}")));
        string[] kinds = ["ReceivePort", "ReceiveLocation", "WorkProcess"];
        string[] anchors = [.. kinds.Select(kind => ScopeLink.Anchor($"{Node}/{kind}"))];
        Assert.Equal(
            anchors,
            tree.FindAll(".tree-row")
                .Select(row => row.Id ?? string.Empty)
                .Where(id => anchors.Contains(id)));
    }

    [Fact]
    public void EveryRowNeedingAttentionSaysFromAndTo()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();

        IReadOnlyList<AngleSharp.Dom.IElement> rows = page.FindAll("section.list .row");
        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Equal(
            $"from In [{Processor}] → to Out",
            row.QuerySelector(".from-to")?.TextContent));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        folder.Dispose();
    }
}
