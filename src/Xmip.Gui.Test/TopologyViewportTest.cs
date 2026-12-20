using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Reading the map never requires accepting tiny labels: zoom and
/// fit change the drawing, while details are opened separately.</summary>
public sealed class TopologyViewportTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    public TopologyViewportTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
    }

    [Theory]
    [InlineData("Zoom in", "zoom-110")]
    [InlineData("Zoom out", "zoom-90")]
    public void TheOperatorCanChangeTheDrawingSize(string action, string size)
    {
        IRenderedComponent<Topology> page = Render<Topology>();

        page.Find($".scope-filter button[aria-label='{action}']").Click();

        Assert.Contains(size, page.Find(".topology-viewport").ClassList);
        Assert.Equal("false", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void TheMapStartsFittedAndReturnsToFitAfterZooming()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        Assert.Contains("zoom-0", page.Find(".topology-viewport").ClassList);
        page.Find("button[aria-label='Zoom in']").Click();
        Assert.Equal("110%", page.Find(".topology-viewport svg").GetAttribute("width"));

        page.Find(".scope-filter button[title='Fit the whole diagram into the canvas']").Click();

        Assert.Contains("zoom-0", page.Find(".topology-viewport").ClassList);
    }

    [Fact]
    public void DetailsCanBeClosedWithoutChangingTheDrawingSize()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        page.Find(".topology-details-toggle").Click();
        Assert.Equal("true", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));

        page.Find(".topology-details-toggle").Click();

        Assert.Equal("false", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
        Assert.Contains("zoom-0", page.Find(".topology-viewport").ClassList);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(7, 1)]
    [InlineData(20, 3)]
    [InlineData(37, 3)]
    public void VariedNativeGridsKeepReadableSpacing(int count, int columns)
    {
        int rows = (count + columns - 1) / columns;
        TopologyNode cluster = new("cluster", null, "arbitrary", TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Configured, 0D, 0D, "");
        TopologyNode[] peers = [.. Enumerable.Range(0, count).Select(number => new TopologyNode(
            $"peer{number}", "cluster", $"EXTRX{number + 1}", TopologyNodeKind.Party,
            $"{s_fixture.Scope}/peer{number}", HealthState.Fine,
            TopologyOrigin.Configured, 0D, 0D, ""))];
        TopologySnapshot snapshot = new([cluster, .. peers], [], DateTimeOffset.UnixEpoch,
            "configured preview", Places: new Dictionary<string, IReadOnlyList<TopologyPlace>>
            {
                ["cluster"] = [.. peers.Select((peer, number) => new TopologyPlace(
                    peer.Id, 1D - (number % columns * 0.085D),
                    rows <= 1 ? 0.5D : number / columns / (double)(rows - 1),
                    TopologyBand.Path, TopologyColumn.RxParty))],
            });
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        double[][] positions = [.. graph.FindAll(".topology-node").Select(node =>
            node.GetAttribute("transform")![10..].TrimEnd(')').Split(' ')
                .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray())];
        Assert.Equal(count, positions.Length);
        for (int first = 0; first < positions.Length; first++)
        {
            for (int second = first + 1; second < positions.Length; second++)
            {
                Assert.True(Math.Abs(positions[first][0] - positions[second][0]) >= 143D
                    || Math.Abs(positions[first][1] - positions[second][1]) >= 83D);
            }
        }
    }

    [Fact]
    public void TheFrameAndViewFollowVisibleContentWithoutMovingNativePlaces()
    {
        static TopologyNode Node(string id, TopologyNodeKind kind, string? parent) => new(
            id, parent, id, kind, $"{s_fixture.Scope}/{id}", HealthState.Fine,
            TopologyOrigin.Both, 0D, 0D, "");
        TopologySnapshot snapshot = new(
            [Node("cluster", TopologyNodeKind.Cluster, null),
                Node("receiver", TopologyNodeKind.Node, "cluster"),
                Node("storage", TopologyNodeKind.Node, "cluster")],
            [], DateTimeOffset.UnixEpoch, "test",
            Places: new Dictionary<string, IReadOnlyList<TopologyPlace>>
            {
                ["cluster"] =
                [
                    new("receiver", 0.2D, 0.4D, TopologyBand.Path, TopologyColumn.Receiving),
                    new("storage", 0.3D, 1D, TopologyBand.Storage, TopologyColumn.Spanning),
                ],
            });
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        double[] view =
        [
            .. graph.Find("svg").GetAttribute("viewBox")!.Split(' ')
                .Select(word => double.Parse(word, CultureInfo.InvariantCulture)),
        ];
        Assert.True(view[2] < 500D);
        Assert.True(view[1] > 50D);
        Assert.True(view[3] < 600D);
        Assert.Equal("126", graph.Find(".focus-frame").GetAttribute("y"));
        Assert.Equal("268", graph.Find(".focus-frame").GetAttribute("height"));
        Assert.Equal(["translate(246.8 198)", "translate(331.2 330)"],
            graph.FindAll(".topology-node").Select(node => node.GetAttribute("transform")));

        graph.Render(parameters => parameters.Add(canvas => canvas.Snapshot,
            snapshot with
            {
                Nodes = [.. snapshot.Nodes.Select(node => node with { Activity = 50D })],
            }));
        double[] after =
        [
            .. graph.Find("svg").GetAttribute("viewBox")!.Split(' ')
                .Select(word => double.Parse(word, CultureInfo.InvariantCulture)),
        ];
        Assert.Equal(view, after);

        graph.Render(parameters => parameters.Add(canvas => canvas.Snapshot,
            snapshot with
            {
                Nodes = [.. snapshot.Nodes.Select(node => node with
                {
                    State = HealthState.Done,
                    Activity = 0D,
                })],
            }));
        Assert.Equal(view, graph.Find("svg").GetAttribute("viewBox")!.Split(' ')
            .Select(word => double.Parse(word, CultureInfo.InvariantCulture)));
        Assert.Equal(["translate(246.8 198)", "translate(331.2 330)"],
            graph.FindAll(".topology-node").Select(node => node.GetAttribute("transform")));
    }
}
