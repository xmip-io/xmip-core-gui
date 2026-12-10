using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Which endpoints take large Messages, as the views the web, the Desktop
/// and the phone share show it with no code of their own: a Location a node
/// started where <c>allow_large_message</c> is on says so in its evidence,
/// <c>started at &lt;address&gt;; takes large Messages</c>
/// (<c>running::publication</c>; ADR-0018, amendment 2026-12-03), and the
/// configuration tree, the topology's inspector and its box's tooltip say it
/// as the node published it; a Location without the switch says nothing of
/// them.
/// </summary>
public sealed class LargeMessageEvidenceTest : BunitContext
{
    private const string Large = "started at /in; takes large Messages";
    private const string Small = "started at /out";

    private static readonly TestCluster Names = TestCluster.Read();
    private static readonly string Receiver = Names.WithRole("receiving");
    private static readonly string Node = $"{Names.Scope}/node/{Receiver}";
    private static readonly string Drawn = $"node/{Receiver}/receive/In";

    private readonly TestFolder _place = new("gui-large");

    private readonly string _published;

    public LargeMessageEvidenceTest()
    {
        _published = $"""
            node = "{Names.Scope}"

            [[records]]
            scope = "{Node}/ReceiveLocation/In"
            state = "fine"
            severity = 0
            evidence = "{Large}"
            observed_unix_nanos = 1789111688000000000

            [[records]]
            scope = "{Node}/SendPort/Out"
            state = "fine"
            severity = 0
            evidence = "{Small}"
            observed_unix_nanos = 1789111688000000000

            [topology]
            observed_unix_nanos = 5

            [[topology.nodes]]
            id = "{Drawn}"
            kind = "endpoint"
            label = "In"
            scope = "{Node}/ReceiveLocation/In"
            state = "fine"
            evidence = "{Large}"

            """;
        string snapshot = _place.Inside($"{Names.Name}-snapshot.xmip");
        File.WriteAllText(snapshot, _published);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(snapshot)));
        Services.AddSingleton(new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void TheConfigurationTreeSaysItOfTheLocationAsTheNodePublishedIt()
    {
        IRenderedComponent<Configuration> tree = Render<Configuration>();

        Assert.Equal(Large, Evidence(tree, $"{Node}/ReceiveLocation/In"));
        Assert.Equal(Small, Evidence(tree, $"{Node}/SendPort/Out"));
    }

    [Fact]
    public void TheTopologySaysItOfTheEndpointInItsInspectorAndOnItsBox()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(ScopeLink.TopologyAt(Drawn));

        Assert.Contains(
            Render<Topology>().FindAll(".topology-inspector dd"),
            said => said.TextContent == Large);

        TopologySnapshot drawing =
            RuntimeLibrary.Rules.Publications.Read(_published, out string refusal)?.Topology
            ?? throw new InvalidOperationException(refusal);
        IRenderedComponent<TopologyGraph> canvas = Render<TopologyGraph>(parameters => parameters
            .Add(graph => graph.Snapshot, drawing)
            .Add(graph => graph.FocusId, "cluster"));
        string title = canvas.Find("g.topology-node title").TextContent;

        Assert.EndsWith(Large, title, StringComparison.Ordinal);
    }

    private static string Evidence(IRenderedComponent<Configuration> tree, string scope)
    {
        return tree.Find($"#{ScopeLink.Anchor(scope)}").QuerySelector(".evidence")?.TextContent
            ?? string.Empty;
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }
}
