using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;

namespace Xmip.Gui.Test;

/// <summary>Blocked communication overrides protocol color and old traffic.</summary>
public sealed class BlockedTopologyTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Theory]
    [InlineData(CommunicationPattern.SendReceive)]
    [InlineData(CommunicationPattern.RequestResponse)]
    [InlineData(CommunicationPattern.PublishConsume)]
    [InlineData(CommunicationPattern.Session)]
    [InlineData(CommunicationPattern.Streaming)]
    [InlineData(CommunicationPattern.Retry)]
    [InlineData(CommunicationPattern.FireAndForget)]
    public void BlockedLinksKeepTheirCauseAndNeverAnimateOldTraffic(CommunicationPattern pattern)
    {
        CommunicationLink failed = new("blocked", "from", "to", pattern,
            TopologyOrigin.Both, "test", HealthState.Done, 20, 10D, 0D, 0D, 2,
            "Permission denied while connecting to the receiver");
        static TopologyNode Node(string id) => new(id, "cluster", id, TopologyNodeKind.Node,
            $"{s_fixture.Scope}/node/{id}", HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        TopologySnapshot snapshot = new(
            [new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster, s_fixture.Scope,
                HealthState.Fine, TopologyOrigin.Both, 0D, 0D, ""), Node("from"), Node("to")],
            [failed], DateTimeOffset.UnixEpoch, "test");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        Assert.Contains("done", graph.Find("g.topology-link").ClassList);
        Assert.Contains("red", graph.Find("g.topology-link").ClassList);
        Assert.Contains("Permission denied", graph.Find("g.topology-link > title").TextContent);
        Assert.Contains("Permission denied",
            graph.Find("path.link-hit").GetAttribute("aria-label"));
        Assert.Empty(graph.FindAll(".pulses-moving, .pulses-still"));
        Assert.Equal(0, Motion.Count(failed));
        Assert.True(Motion.Count(failed with { State = HealthState.Fine }) > 0);
    }

    [Fact]
    public void BlockedLineColorOverridesProtocolStyles()
    {
        CssRule blocked = Assert.Single(Stylesheet.Gui.For(".topology-link.done .link-line"),
            rule => rule.Says("stroke", "var(--mood)"));
        foreach (string pattern in new[] { "session", "publish-consume", "retry" })
        {
            Assert.All(Stylesheet.Gui.For($".topology-link.{pattern} .link-line"),
                rule => Assert.True(blocked.At > rule.At));
        }
    }
}
