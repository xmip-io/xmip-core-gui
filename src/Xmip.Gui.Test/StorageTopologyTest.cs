using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Operate;

namespace Xmip.Gui.Test;

public sealed class StorageTopologyTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Theory]
    [InlineData(HealthState.Fine, 0D, 0)]
    [InlineData(HealthState.Fine, 2D, 2)]
    [InlineData(HealthState.Done, 2D, 0)]
    public void ArbitrationHasItsOwnRateAndOnlyMovesForLiveExchanges(
        HealthState state, double rate, int dots)
    {
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        static TopologyNode Node(string id, string role) => new(
            id, "cluster", id, TopologyNodeKind.Node, $"{s_fixture.Scope}/node/{id}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", role);
        CommunicationLink exchange = new("grant", "ledger", "arbiter",
            CommunicationPattern.RequestResponse, TopologyOrigin.Both,
            "Xmip Witness", state, 11, rate, 0D, 0D, 0, "");
        TopologySnapshot snapshot = new(
            [cluster, Node("ledger", "storage"), Node("arbiter", "witness")],
            [exchange], DateTimeOffset.UnixEpoch, "arbitration");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));
        Assert.Single(graph.FindAll(".link-line"));
        Assert.Equal(dots, graph.FindAll("animateMotion").Count);
        Assert.Contains("witness requests", graph.Markup);
        Assert.DoesNotContain("Journeys:", graph.Markup);
    }

    [Theory]
    [InlineData("receiving")]
    [InlineData("sending")]
    [InlineData("work-processing")]
    [InlineData("storage")]
    public void PeakPressureUsesTheSameScaleForEveryRole(string role)
    {
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        TopologyNode member = new("member", "cluster", "member", TopologyNodeKind.Node,
            s_fixture.NodeScope(0), HealthState.Fine, TopologyOrigin.Both,
            0.375D, 0D, "", role);
        TopologySnapshot snapshot = new([cluster, member], [], DateTimeOffset.UnixEpoch, "test");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));
        Assert.Equal("31.5", graph.Find(".node-load").GetAttribute("width"));
        graph.Render(parameters => parameters.Add(canvas => canvas.Snapshot,
            snapshot with { Nodes = [cluster, member with { Load = 0, HasLoad = false }] }));
        Assert.Empty(graph.FindAll(".node-load"));
        Assert.Contains("Peak pressure unavailable", graph.Markup);
    }

    [Theory]
    [InlineData(HealthState.Fine, 0D, false)]
    [InlineData(HealthState.Fine, 50000D, true)]
    [InlineData(HealthState.Done, 50000D, false)]
    public void ReplicationKeepsItsLineAndOnlyMovingWritesShowTwoQuietDots(
        HealthState state, double rate, bool moving)
    {
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        static TopologyNode Store(string id, int place) => new(
            id, "cluster", id, TopologyNodeKind.Node, $"{s_fixture.Scope}/node/{id}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", "storage", place);
        CommunicationLink copy = new("copy", "first", "second", CommunicationPattern.Streaming,
            TopologyOrigin.Both, "Xmip Storage", state, 10, rate, 0D, 0D, 0, "",
            TopologyRelation.CopiesTo);
        TopologySnapshot snapshot = new([cluster, Store("first", 0), Store("second", 1)],
            [copy], DateTimeOffset.UnixEpoch, "replication");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));
        Assert.Single(graph.FindAll(".copies-to .link-line"));
        if (state == HealthState.Done)
        {
            Assert.Contains("done", graph.Find(".copies-to").ClassList);
        }
        if (moving)
        {
            AngleSharp.Dom.IElement[] dots = [.. graph.FindAll(".copies-to animateMotion")];
            Assert.Equal(2, dots.Length);
            Assert.All(dots, dot => Assert.Equal("5s", dot.GetAttribute("dur")));
            Assert.Equal("-2.5s", dots[1].GetAttribute("begin"));
            Assert.All(graph.FindAll(".copies-to circle"),
                dot => Assert.Equal("6", dot.GetAttribute("r")));
        }
        else
        {
            Assert.Empty(graph.FindAll(".copies-to circle"));
        }
    }

    [Fact]
    public void EachActiveStoreHasOneClusterLineAndBadgeEvenWithSeveralClients()
    {
        static TopologyNode Node(string name, string roles, int? place = null) => new(
            name, "cluster", name, TopologyNodeKind.Node, $"{s_fixture.Scope}/node/{name}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", roles, place);
        static CommunicationLink Write(string client, string store) => new(
            $"{client}-{store}", client, store, CommunicationPattern.PublishConsume,
            TopologyOrigin.Both, "Xmip Storage", HealthState.Fine, 8, 1D, 0D, 0D, 0, "",
            TopologyRelation.WritesInto);
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        TopologySnapshot snapshot = new(
            [cluster, Node("east", "storage", 0), Node("west", "storage", 1),
                Node("backup", "storage", 2), Node("worker", "work-processing"),
                Node("sender", "sending")],
            [Write("worker", "east"), Write("sender", "east"), Write("sender", "west"),
                Write("east", "backup") with { Relation = TopologyRelation.CopiesTo }],
            DateTimeOffset.UnixEpoch, "two active stores");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        Assert.Equal(2, graph.FindAll(".storage-access .link-line").Count);
        double FrameValue(string name) => double.Parse(
            graph.Find(".focus-frame").GetAttribute(name)!,
            System.Globalization.CultureInfo.InvariantCulture);
        double center = FrameValue("x") + (FrameValue("width") / 2D);
        double bottom = FrameValue("y") + FrameValue("height");
        string start = FormattableString.Invariant($"M {center} {bottom} C ");
        string[] paths =
        [
            .. graph.FindAll(".storage-access .link-line").Select(line => line.GetAttribute("d")!),
        ];
        Assert.All(paths, path => Assert.StartsWith(start, path, StringComparison.Ordinal));
        Assert.NotEqual(paths[0], paths[1]);
        Assert.Equal(2, graph.FindAll(".storage-access animateMotion").Count);
        Assert.Equal(2, graph.FindAll(".storage-badge.serving").Count);
        Assert.Single(graph.FindAll(".storage-badge:not(.serving)"));
        Assert.Single(graph.FindAll(".copies-to .link-line"));
        Assert.Contains(graph.FindAll(".storage-access > title"), title =>
            title.TextContent.Contains("worker to east", StringComparison.Ordinal)
            && title.TextContent.Contains("sender to east", StringComparison.Ordinal));
        graph.Render(parameters => parameters.Add(canvas => canvas.MotionPaused, true));
        Assert.Empty(graph.FindAll("animateMotion"));
        Assert.Equal(2, graph.FindAll(".storage-badge.serving").Count);

        CommunicationLink idle = Write("worker", "backup") with
        {
            Origin = TopologyOrigin.Configured,
            Volume = 0,
            Rate = 0D,
        };
        TopologySnapshot switched = new(snapshot.Nodes, [idle], DateTimeOffset.UnixEpoch, "idle");
        graph.Render(parameters => parameters.Add(canvas => canvas.Snapshot, switched)
            .Add(canvas => canvas.MotionPaused, false));
        Assert.Single(graph.FindAll(".storage-access .link-line"));
        Assert.Empty(graph.FindAll("animateMotion"));
        Assert.Single(graph.FindAll(".storage-badge.serving"));
        Assert.Equal(2, graph.FindAll(".storage-badge:not(.serving)").Count);
        Assert.Contains("backup", graph.Find(".storage-badge.serving").ParentElement!.TextContent);

        TopologySnapshot election = new(
            [cluster, Node("east", "storage", 0) with { Standing = "Storage, finding" },
                Node("backup", "storage", 1) with { HasFailure = true },
                Node("worker", "work-processing")],
            [idle with { State = HealthState.Done }], DateTimeOffset.UnixEpoch, "electing");
        graph.Render(parameters => parameters.Add(canvas => canvas.Snapshot, election));
        Assert.Empty(graph.FindAll(".storage-badge"));
        Assert.Single(graph.FindAll(".storage-access.red .link-line"));
    }

    [Fact]
    public void ReadsAndWritesAnimateInOppositeDirectionsWithoutAddingAnotherStorageLine()
    {
        static TopologyNode Node(string name, string roles, int? place = null) => new(
            name, null, name, TopologyNodeKind.Node,
            $"{s_fixture.Scope}/node/{name}", HealthState.Fine,
            TopologyOrigin.Both, 0D, 0D, "", roles, place);
        CommunicationLink written = new("write", "worker", "primary",
            CommunicationPattern.PublishConsume, TopologyOrigin.Both, "Xmip Storage",
            HealthState.Fine, 13, 2D, 0D, 0D, 0, "written", TopologyRelation.WritesInto);
        CommunicationLink taken = written with
        {
            Id = "read",
            From = "primary",
            To = "worker",
            Rate = 3D,
            Relation = TopologyRelation.HandsWorkTo,
        };
        TopologySnapshot snapshot = new(
            [Node("worker", "work-processing"), Node("primary", "storage", 0)],
            [written, taken], DateTimeOffset.UnixEpoch, "measured storage traffic");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot));

        Assert.Single(graph.FindAll(".link-line"));
        Assert.Equal(2, graph.FindAll(".pulses-moving animateMotion").Count);
        Assert.Single(graph.FindAll(".pulses-moving animateMotion[keyPoints='1;0']"));
        Assert.Empty(graph.FindAll(".link-figure"));
        graph.Render(parameters => parameters.Add(canvas => canvas.MotionPaused, true));
        Assert.Empty(graph.FindAll("animateMotion"));
        Assert.Equal(2, graph.FindAll(".pulses-still .flow-particle").Count);
    }

    [Fact]
    public void ActiveStorageUsesTheSamePulseSizeAsMessageHandovers()
    {
        TopologyNode cluster = new("cluster", null, s_fixture.Name, TopologyNodeKind.Cluster,
            s_fixture.Scope, HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "");
        TopologyNode Node(string name, string roles, int? place = null) => new(
            name, "cluster", name, TopologyNodeKind.Node, $"{s_fixture.Scope}/node/{name}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", roles, place);
        CommunicationLink Link(string from, string to, TopologyRelation relation) => new(
            $"{from}-{to}-{relation}", from, to, CommunicationPattern.PublishConsume,
            TopologyOrigin.Both, "Xmip Storage", HealthState.Fine, 8, 1D, 0D, 0D, 0, "", relation);
        TopologySnapshot snapshot = new(
            [cluster, Node("primary", "storage", 0), Node("standby", "storage", 1),
                Node("worker", "work-processing"), Node("sender", "sending")],
            [Link("worker", "primary", TopologyRelation.WritesInto),
                Link("primary", "worker", TopologyRelation.HandsWorkTo) with
                { Origin = TopologyOrigin.Configured, Volume = 0, Rate = 0D },
                Link("primary", "standby", TopologyRelation.CopiesTo),
                Link("worker", "sender", TopologyRelation.HandsWorkTo)],
            DateTimeOffset.UnixEpoch, "test");
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot).Add(canvas => canvas.FocusId, "cluster"));

        Assert.Equal(2, graph.FindAll(".topology-link.storage").Count);
        Assert.Single(graph.FindAll(".topology-link.storage-access .link-line"));
        Assert.Empty(graph.FindAll(".storage-access .link-figure"));
        Assert.Equal(
            graph.Find(".hands-work-to:not(.storage) .pulses-moving .flow-particle")
                .GetAttribute("r"),
            graph.Find(".storage-access .pulses-moving .flow-particle").GetAttribute("r"));
        Assert.Empty(graph.FindAll(".storage .travel-symbol"));
        Assert.Null(graph.Find(".storage-access .link-line").GetAttribute("marker-end"));
        Assert.Single(graph.FindAll(".topology-link.hands-work-to:not(.storage)"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneConnectionPreservesBothMeasurementsAndEitherDirectionsFailure(bool reversed)
    {
        static TopologyNode Node(string name, int? place = null) => new(
            name, null, name, TopologyNodeKind.Node, $"{s_fixture.Scope}/node/{name}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "", "", place);
        CommunicationLink written = new("write", "worker", "primary",
            CommunicationPattern.PublishConsume, TopologyOrigin.Both, "Xmip Storage",
            HealthState.Fine, 13, 2D, 0D, 0D, 0, "written", TopologyRelation.WritesInto);
        CommunicationLink taken = written with
        {
            Id = "read",
            From = "primary",
            To = "worker",
            Volume = 29,
            Rate = 3D,
            State = HealthState.Done,
            Evidence = "Permission denied",
            Relation = TopologyRelation.HandsWorkTo,
        };
        TopologySnapshot snapshot = new([Node("worker"), Node("primary", 0)],
            reversed ? [taken, written] : [written, taken], DateTimeOffset.UnixEpoch, "test");
        CommunicationLink? selected = null;
        IRenderedComponent<TopologyGraph> graph = Render<TopologyGraph>(parameters => parameters
            .Add(canvas => canvas.Snapshot, snapshot)
            .Add(canvas => canvas.OnSelectLink, link => selected = link));

        Assert.Single(graph.FindAll(".topology-link"));
        Assert.Contains("done", graph.Find(".topology-link").ClassList);
        string title = graph.Find(".topology-link > title").TextContent;
        Assert.Contains("13", title);
        Assert.Contains("29", title);
        Assert.Contains("Permission denied", title);
        Assert.Contains("from worker to primary", title);
        Assert.Contains("from primary to worker", title);
        graph.Find(".link-hit").Click();
        Assert.Same(taken, selected);
        Assert.Equal(2, snapshot.Links.Count);
        Assert.Single(graph.FindAll(".pulses-moving animateMotion"));
        Assert.Equal(reversed ? "1;0" : null,
            graph.Find(".pulses-moving animateMotion").GetAttribute("keyPoints"));
    }
}
