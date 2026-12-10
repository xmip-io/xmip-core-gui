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

    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_node = $"{s_names.Scope}/node/{s_receiver}";
    private static readonly string s_drawn = $"node/{s_receiver}/receive/In";

    private readonly TestFolder _place = new("gui-large");

    private readonly string _published;

    public LargeMessageEvidenceTest()
    {
        _published = $"""
            node = "{s_names.Scope}"

            [[records]]
            scope = "{s_node}/ReceiveLocation/In"
            state = "fine"
            severity = 0
            evidence = "{Large}"
            observed_unix_nanos = 1789111688000000000

            [[records]]
            scope = "{s_node}/SendPort/Out"
            state = "fine"
            severity = 0
            evidence = "{Small}"
            observed_unix_nanos = 1789111688000000000

            [topology]
            observed_unix_nanos = 5

            [[topology.nodes]]
            id = "{s_drawn}"
            kind = "endpoint"
            label = "In"
            scope = "{s_node}/ReceiveLocation/In"
            state = "fine"
            evidence = "{Large}"

            """;
        string snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(snapshot, _published);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(snapshot)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void TheConfigurationTreeSaysItOfTheLocationAsTheNodePublishedIt()
    {
        IRenderedComponent<Configuration> tree = Render<Configuration>();

        Assert.Equal(Large, Evidence(tree, $"{s_node}/ReceiveLocation/In"));
        Assert.Equal(Small, Evidence(tree, $"{s_node}/SendPort/Out"));
    }

    [Fact]
    public void TheTopologySaysItOfTheEndpointInItsInspectorAndOnItsBox()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(ScopeLink.TopologyAt(s_drawn));

        Assert.Contains(
            Render<Topology>().FindAll(".topology-inspector dd"),
            said => said.TextContent == Large);

        Assert.True(
            RuntimeLibrary.Rules.Publications.TryRead(
                _published, out Publication? published, out string? refusal),
            refusal);
        Assert.NotNull(published.Topology);
        TopologySnapshot drawing = published.Topology;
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
