using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Configuration owns every route; failures change only current observations.</summary>
public sealed class TopologyObservationsTest
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public void AFailedLeafMarksTheNodesBorderWithoutChangingItsAggregateMood()
    {
        TopologySnapshot configured = Design();
        TopologySnapshot observed = configured with
        {
            Nodes = [.. configured.Nodes.Select(node => node with { State = HealthState.Holding })],
        };
        ScopeIndex index = ScopeIndex.Build(
            [new HealthRecord(configured.Nodes[0].Scope + "/ReceiveLocation/entry/transport",
                HealthState.Done, 90, "connection refused", DateTimeOffset.UnixEpoch)],
            [], 1, "live");
        TopologySnapshot shown = TopologyObservations.Over(configured, observed, true, index);
        Assert.True(shown.Nodes[0].HasFailure);
        Assert.Equal(HealthState.Holding, shown.Nodes[0].State);
    }

    [Fact]
    public void MissingNodePublicationsCannotRemoveConfiguredRoutesOrPositions()
    {
        TopologySnapshot configured = Design();
        TopologySnapshot observed = configured with
        {
            Nodes = [configured.Nodes[0] with { State = HealthState.Done }],
            Links = [],
        };
        TopologySnapshot shown = TopologyObservations.Over(configured, observed, true);
        Assert.Equal(configured.Nodes.Select(node => node.Id), shown.Nodes.Select(node => node.Id));
        CommunicationLink failed = Assert.Single(shown.Links);
        Assert.Equal(configured.Links[0].Id, failed.Id);
        Assert.Equal(HealthState.Done, failed.State);
        Assert.False(failed.HasJourneyRate);
        Assert.Null(failed.PayloadRate);
        Assert.Same(configured.Places, shown.Places);
    }

    [Fact]
    public void LostMonitoringKeepsTheWholeConfiguredMapWithoutReplayingTraffic()
    {
        TopologySnapshot configured = Design();
        TopologySnapshot shown = TopologyObservations.Over(configured,
            TopologySnapshot.Empty("connection lost"), false);
        Assert.Equal(configured.Nodes.Count, shown.Nodes.Count);
        Assert.Equal(configured.Links.Count, shown.Links.Count);
        Assert.All(shown.Links, link => Assert.False(link.HasJourneyRate));
        Assert.All(shown.Nodes, node => Assert.Equal(0, node.Activity));
    }

    [Fact]
    public void WorkingRoutesKeepMeasuredTrafficAndUnconfiguredRoutesAreExcluded()
    {
        TopologySnapshot configured = Design();
        CommunicationLink measured = configured.Links[0] with
        {
            Origin = TopologyOrigin.Both,
            State = HealthState.Fine,
            Rate = 34,
            CountsJourneys = true,
            HasJourneyRate = true,
        };
        TopologySnapshot observed = configured with
        {
            Links = [measured, measured with { Id = "unconfigured" }],
        };
        TopologySnapshot shown = TopologyObservations.Over(configured, observed, true);
        Assert.Equal(measured, Assert.Single(shown.Links));
        Assert.Same(configured.Places, shown.Places);
    }

    private static TopologySnapshot Design()
    {
        string input = s_fixture.Nodes[0];
        string output = s_fixture.Nodes[1];
        TopologyNode first = new($"node/{input}", null, input, TopologyNodeKind.Node,
            s_fixture.NodeScope(0), HealthState.Paused,
            TopologyOrigin.Configured, 0, 0, "configured");
        TopologyNode second = first with { Id = $"node/{output}", Label = output };
        CommunicationLink route = new("route", first.Id, second.Id,
            CommunicationPattern.SendReceive, TopologyOrigin.Configured, "tcp", HealthState.Paused,
            0, 0, 0, 0, 0, "configured");
        return new([first, second], [route], DateTimeOffset.UnixEpoch, "configuration",
            Places: new Dictionary<string, IReadOnlyList<TopologyPlace>>());
    }

    [Fact]
    public void SharedNodesKeepTheirLiveStatusWithinEachConfigurationsOwnMap()
    {
        TopologySnapshot configured = Design();
        TopologySnapshot another = configured with
        {
            Nodes = [.. configured.Nodes.Select(node => node with
            {
                Scope = node.Scope.Replace("/test/", "/another/", StringComparison.Ordinal),
            })],
            Links = [configured.Links[0] with { Rate = 99, HasJourneyRate = true }],
        };
        TopologySnapshot shown = TopologyObservations.Over(configured, another, true);
        Assert.True(Assert.Single(shown.Links).HasJourneyRate);
        Assert.Equal(configured.Nodes.Select(node => node.Scope),
            shown.Nodes.Select(node => node.Scope));
    }
}
