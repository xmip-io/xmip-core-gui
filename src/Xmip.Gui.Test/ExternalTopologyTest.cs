using AngleSharp.Dom;
using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed class ExternalTopologyTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExternalCurvesMeetBoxSidesWithoutCurlingAcrossNarrowGaps(bool outgoing)
    {
        static TopologyNode Node(string id, TopologyNodeKind kind) => new(
            id, null, id, kind, $"{s_fixture.Scope}/{id}", HealthState.Fine,
            TopologyOrigin.Both, 0D, 0D, "configured");
        CommunicationLink link = new("crossing", "from", "to", CommunicationPattern.SendReceive,
            TopologyOrigin.Both, "tcp", HealthState.Fine, 1, 1D, 0D, 0D, 0, "configured");
        TopologySnapshot snapshot = new(
            [Node("from", outgoing ? TopologyNodeKind.Node : TopologyNodeKind.Party),
                Node("to", outgoing ? TopologyNodeKind.Party : TopologyNodeKind.Node)],
            [link], DateTimeOffset.UnixEpoch, "test", Places:
            new Dictionary<string, IReadOnlyList<TopologyPlace>>
            {
                [string.Empty] = [
                    new("from", 0D, 0.35D, TopologyBand.Path, TopologyColumn.Receiving),
                    new("to", 0.18D, 0.65D, TopologyBand.Path, TopologyColumn.Sending)],
            });
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.MotionPaused, true));
        string[] curve = graph.Find(".link-line").GetAttribute("d")!
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("C", curve[3]);
        Assert.Equal(curve[2], curve[5]); // First tangent leaves the side horizontally.
        Assert.Equal(curve[7], curve[9]); // Last tangent meets the side horizontally.
        Assert.NotEqual(curve[2], curve[9]); // The boxes are on different rows.
    }

    [Theory]
    [InlineData("OutsideSender", "Partner One, Partner Two")]
    [InlineData("OutsideReceiver", "Partner Three")]
    public void MachineAndAssociatedPartiesComeFromThePublishedLabel(string name, string parties)
    {
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        TopologyNode peer = new("external", "cluster", $"{name}\n{parties}",
            TopologyNodeKind.Party, $"{s_fixture.Scope}/party/external", HealthState.Fine,
            TopologyOrigin.Both, 0D, 0D, "configured by the environment");
        TopologySnapshot snapshot = new([cluster, peer], [], DateTimeOffset.UnixEpoch, "test");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        Assert.Equal(name, graph.Find(".node-label").TextContent);
        Assert.Equal([parties, "External"],
            graph.FindAll(".node-kind").Select(element => element.TextContent));
    }

    [Theory]
    [InlineData(CommunicationPattern.SendReceive, false)]
    [InlineData(CommunicationPattern.SendReceive, true)]
    [InlineData(CommunicationPattern.RequestResponse, false)]
    [InlineData(CommunicationPattern.RequestResponse, true)]
    public void ExternalConnectionsOpenTheirDetailsWithoutFixedArrowSymbols(
        CommunicationPattern pattern, bool outgoing)
    {
        static TopologyNode Node(string name, TopologyNodeKind kind) => new(
            name, null, name, kind, $"{s_fixture.Scope}/{name}", HealthState.Fine,
            TopologyOrigin.Configured, 0D, 0D, "");
        CommunicationLink link = new("external", outgoing ? "inside" : "outside",
            outgoing ? "outside" : "inside", pattern, TopologyOrigin.Configured,
            "test", HealthState.Fine, 0, 0D, 0D, 0D, 0, "");
        TopologySnapshot snapshot = new(
            [Node("inside", TopologyNodeKind.Node), Node("other", TopologyNodeKind.Node),
                Node("outside", TopologyNodeKind.Party)],
            [link, link with { Id = "internal", From = "inside", To = "other" }],
            DateTimeOffset.UnixEpoch, "test");
        CommunicationLink? selected = null;
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.MotionPaused, true)
            .Add(canvas => canvas.OnSelectLink, chosen => selected = chosen));

        Assert.Equal(2, graph.FindAll(".topology-link").Count);
        Assert.Empty(graph.FindAll(".travel-symbol"));
        graph.Find(".external-link .link-hit").Click();
        Assert.Same(link, selected);
        foreach (IElement path in graph.FindAll(".link-line"))
        {
            Assert.Null(path.GetAttribute("marker-end"));
            Assert.Null(path.GetAttribute("marker-start"));
        }
        Assert.False(string.IsNullOrEmpty(
            graph.Find(".external-link .link-hit").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrEmpty(graph.Find(".external-link > title").TextContent));
        Assert.Empty(graph.FindAll("animateMotion"));
        Assert.Empty(graph.FindAll(".topology-exchanges"));
        Assert.Equal(English.Meaning(pattern),
            Assert.Single(graph.FindAll(".topology-legend-items > span:not(.relation)"))
                .GetAttribute("title"));
    }
}
