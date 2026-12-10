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
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_processor = s_names.WithRole("work-processing");
    private static readonly string s_node = $"{s_names.Scope}/node/{s_processor}";
    private readonly TestFolder _folder = new("served");

    public ServedWordsTest()
    {
        string path = _folder.Inside("served.xmip");
        File.WriteAllText(path, $$"""
            node = "{{s_names.Scope}}"

            [run]
            cluster = "{{s_names.Name}}"
            tests = ["Carried"]
            nodes = ["{{s_processor}}"]
            real = ["{{s_processor}}"]

            [[records]]
            scope = "{{s_node}}/ReceiveLocation/In"
            state = "fine"

            [[records]]
            scope = "{{s_node}}/ReceiveLocation/In/delivery"
            state = "stressed"
            severity = 60
            evidence = "a document no Subscription takes was dropped"

            [[records]]
            scope = "{{s_node}}/Subscription/onward"
            state = "fine"

            [[subscriptions]]
            node = "{{s_node}}"
            name = "onward"
            send_ports = ["Out"]

            [topology]
            observed_unix_nanos = 5

            [[topology.nodes]]
            id = "node/{{s_processor}}"
            kind = "node"
            scope = "{{s_node}}"

            [[topology.nodes]]
            id = "node/{{s_processor}}/receive/In"
            parent = "node/{{s_processor}}/receive"
            kind = "endpoint"
            scope = "{{s_node}}/ReceiveLocation/In"

            [[topology.links]]
            id = "in"
            from = "node/{{s_processor}}/receive/In"
            to = "node/{{s_processor}}/process/onward"
            """);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(path)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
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
            .NavigateTo(ScopeLink.Monitor($"{s_node}/ReceiveLocation"));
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
        string path = _folder.Inside("undrawn.xmip");
        File.WriteAllText(path, $$"""
            node = "{{s_names.Scope}}"

            [[records]]
            scope = "{{s_node}}/WorkProcess/Assembly"
            state = "fine"

            [[records]]
            scope = "{{s_node}}/ReceiveLocation/Returns"
            state = "fine"

            [[records]]
            scope = "{{s_node}}/ReceivePort/Orders/ReceiveLocation/In"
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
            named.Select(scope => ClusterViewsTest.KindOf(tree, $"{s_node}/{scope}")));
        string[] kinds = ["ReceivePort", "ReceiveLocation", "WorkProcess"];
        string[] anchors = [.. kinds.Select(kind => ScopeLink.Anchor($"{s_node}/{kind}"))];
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
            $"from In [{s_processor}] → to Out",
            row.QuerySelector(".from-to")?.TextContent));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _folder.Dispose();
    }
}
