using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The map focuses on roles (the owner, 2026-11-12: <i>We got to straighten
/// out the map. It has to focus on roles</i>; <i>Related by its role in the
/// cluster, not by name</i>; ADR-0052 and ADR-0056, amendments 2026-11-13):
/// every node stands where the runtime's layout puts it, scaled from the unit
/// square, and traffic moves none of them; a node says on hover what it is
/// for (<i>There has to be a tooltip, regardless of Web or MAUI. what are nodes
/// purpose</i>), on the Topology and on the Monitor; a line says how its ends
/// are related, and the legend names the relations. Web and Desktop render
/// these components alike.
/// </summary>
public sealed class TopologyRolesTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_operator = s_names.WithRole("operational");
    private static readonly string s_primary = s_names.WithRole("storage");
    private static readonly string s_standby =
        s_names.Nodes.Last(node => Declared(node) == "storage");

    public TopologyRolesTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void ANodesTooltipSaysWhatItsRolesAreForAndAThingThatIsNoNodeSaysNone()
    {
        IRenderedComponent<TopologyGraph> canvas = Drawn(Mapped(busy: false));

        foreach (string node in (string[])[s_receiver, s_primary, s_standby, s_sender, s_operator])
        {
            string title = Node(canvas, node).QuerySelector("title")!.TextContent;

            Assert.EndsWith(
                $"\n{English.Purpose(Declared(node))}", title, StringComparison.Ordinal);
        }

        // Operational and monitoring: a role a line.
        Assert.Equal(2, English.Purpose(Declared(s_operator)).Split('\n').Length);

        string staging = $"node/{s_names.Nodes[0]}/receive";
        TopologyNode stage = new(
            staging, null, "receive", TopologyNodeKind.Stage,
            $"{s_names.Scope}/node/{s_names.Nodes[0]}/ReceivePort", HealthState.Fine,
            TopologyOrigin.Both, 0D, 0D,
            "said");
        string staged = Node(Drawn(new TopologySnapshot(
            [stage], [], DateTimeOffset.UnixEpoch, "drawn for the test")), "receive")
            .QuerySelector("title")!.TextContent;
        Assert.DoesNotContain('\n', staged);
    }

    [Fact]
    public void EveryNodeStandsWhereTheRuntimeLaidItOutScaledAndTrafficMovesNone()
    {
        TopologySnapshot quiet = Mapped(busy: false);
        IRenderedComponent<TopologyGraph> canvas = Drawn(quiet);
        IReadOnlyList<TopologyPlace> places = quiet.PlacesAt("cluster");

        Assert.Equal(5, places.Count);
        foreach (TopologyPlace place in places)
        {
            string label = quiet.Nodes.Single(node => node.Id == place.Id).Label;

            Assert.Equal(Scaled(place.X, place.Y), Node(canvas, label).GetAttribute("transform"));
        }

        // By role, as the Reference Environment map stands them (ADR-0052,
        // amendment 2026-12-05): the operation band on top, receiving left of
        // sending on the path, Xmip Storage beneath it, the standby right of
        // its primary.
        Assert.True(Down(canvas, s_operator) < Down(canvas, s_receiver));
        Assert.True(Across(canvas, s_receiver) < Across(canvas, s_sender));
        Assert.True(Down(canvas, s_receiver) < Down(canvas, s_primary));
        Assert.Equal(Down(canvas, s_primary), Down(canvas, s_standby));
        Assert.True(Across(canvas, s_primary) < Across(canvas, s_standby));

        // Traffic changes nothing: the same map drawn busy, every line used
        // and a line no relation explains observed beside them.
        IRenderedComponent<TopologyGraph> busy = Drawn(Mapped(busy: true));
        Assert.Equal(Transforms(canvas), Transforms(busy));
        IEnumerable<string> figures = busy.FindAll("g.topology-link .link-figure")
            .Select(figure => figure.TextContent.Trim());
        Assert.All(figures, figure => Assert.Equal("–", figure));
        Assert.Contains(busy.FindAll("g.topology-link > title"), title =>
            title.TextContent.Contains("310/s", StringComparison.Ordinal));
    }

    [Fact]
    public void AThingTheSnapshotGivesNoPlaceStandsInTheBottomRowInSnapshotOrder()
    {
        static TopologyNode Thing(string name) => new(
            $"node/{name}", "cluster", name, TopologyNodeKind.Node, $"{s_names.Scope}/node/{name}",
            HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "said", Declared(name));

        TopologySnapshot drawn = new(
            [
                new("cluster", null, s_names.Name, TopologyNodeKind.Cluster, s_names.Scope,
                    HealthState.Fine, TopologyOrigin.Both, 0D, 0D, "said"),
                Thing(s_sender), Thing(s_receiver), Thing(s_operator),
            ],
            [],
            DateTimeOffset.UnixEpoch,
            "drawn for the test",
            Places: new Dictionary<string, IReadOnlyList<TopologyPlace>>
            {
                ["cluster"] =
                [
                    new($"node/{s_receiver}", 0D, 1D, TopologyBand.Path, TopologyColumn.TxParty),
                    new($"node/{s_operator}", 0.5D, 0.25D, TopologyBand.Operation,
                        TopologyColumn.Spanning),
                ],
            });
        IRenderedComponent<TopologyGraph> canvas = Drawn(drawn);

        Assert.Equal(Scaled(0D, 1D), Node(canvas, s_receiver).GetAttribute("transform"));
        Assert.Equal(Scaled(0.5D, 0.25D), Node(canvas, s_operator).GetAttribute("transform"));
        // The one thing laid out nowhere, centered in the frame's bottom row.
        Assert.Equal("translate(500 385)", Node(canvas, s_sender).GetAttribute("transform"));
        Assert.Equal(
            [s_sender, s_receiver, s_operator],
            canvas.FindAll("g.topology-node .node-label").Select(label => label.TextContent));
    }

    [Fact]
    public void TheLegendNamesEveryRelationButTrafficAndTheInspectorSaysEachLinks()
    {
        TopologySnapshot drawn = Mapped(busy: true);
        IRenderedComponent<TopologyGraph> canvas = Drawn(drawn);

        Assert.Equal(
            Enum.GetValues<TopologyRelation>()
                .Where(relation => relation is TopologyRelation.WritesInto
                    or TopologyRelation.HandsWorkTo or TopologyRelation.CopiesTo)
                .Select(English.Name),
            canvas.FindAll(".topology-legend span.relation").Select(span => span.TextContent));
        // Each entry says on hover what its line means, in the runtime's
        // words (the owner, 2026-12-09: the legend stays, like the status bar).
        Assert.Equal(
            drawn.Links.Select(link => link.Pattern).Distinct().Order()
                .Select(English.Meaning).Concat(
                Enum.GetValues<TopologyRelation>()
                    .Where(relation => relation is TopologyRelation.WritesInto
                        or TopologyRelation.HandsWorkTo or TopologyRelation.CopiesTo)
                    .Select(English.Meaning)),
            canvas.FindAll(".topology-legend span").Select(span => span.GetAttribute("title")));
        Assert.All(
            canvas.FindAll(".topology-legend span"),
            span => Assert.EndsWith(".", span.GetAttribute("title"), StringComparison.Ordinal));
        Assert.Contains("copies-to", Line(canvas, "copies").ClassList);

        IRenderedComponent<TopologyInspector> inspector = Render<TopologyInspector>(
            parameters => parameters
                .Add(shown => shown.Snapshot, drawn)
                .Add(shown => shown.FocusNode, drawn.Nodes.Single(node => node.Id == "cluster")));
        IElement copies = inspector.FindAll(".topology-traffic li").Single(item =>
            item.QuerySelector(".ends")!.TextContent == $"{s_primary} → {s_standby}");
        Assert.Equal(
            (English.Name(TopologyRelation.CopiesTo), "48,213 · 310/s",
                English.Name(TopologyOrigin.Both), $"copies {s_primary}"),
            (copies.QuerySelector(".relation")!.TextContent,
                copies.QuerySelector(".figure")!.TextContent,
                copies.QuerySelector(".origin")!.TextContent,
                copies.QuerySelector(".evidence")!.TextContent));
    }

    [Fact]
    public void ANodesRowOnTheMonitorSaysOnHoverWhatTheNodeIsFor()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();
        IElement row = page.FindAll("section.nodes .row").Single(item =>
            item.QuerySelector("a.scope")!.TextContent.Trim() == s_receiver);

        // The fixture's receiving node publishes that it declares receiving.
        Assert.Equal(English.Purpose("receiving"), row.GetAttribute("title"));
        Assert.All(
            page.FindAll("section.nodes .row"),
            item => Assert.False(string.IsNullOrEmpty(item.GetAttribute("title"))));
    }

    /// <summary>Election moves the role ribbons while each store stays in its slot.</summary>
    [Fact]
    public void StorageRolesChangeWithoutMovingTheBoxes()
    {
        TopologySnapshot reported = Mapped(busy: false, standing: (s_primary, s_standby));
        IRenderedComponent<TopologyGraph> canvas = Drawn(reported);

        Assert.Equal("Storage, primary", Kind(canvas, s_primary));
        AssertRibbon(canvas, s_primary, "A", "Active");
        AssertRibbon(canvas, s_standby, "P", "Passive");
        Assert.Single(canvas.FindAll(".storage-access .link-line"));
        Assert.Empty(canvas.FindAll(".storage-access animateMotion"));
        Assert.Equal("Storage, standby", Kind(canvas, s_standby));
        Assert.Equal(English.Name(TopologyNodeKind.Node), Kind(canvas, s_receiver));
        Assert.StartsWith(
            $"{s_standby}: Storage, standby, ",
            Node(canvas, s_standby).QuerySelector("title")!.TextContent,
            StringComparison.Ordinal);
        Assert.True(Across(canvas, s_primary) < Across(canvas, s_standby));
        TopologyNode cluster = reported.Nodes.Single(node => node.Id == "cluster");
        IRenderedComponent<TopologyInspector> inspector = Render<TopologyInspector>(
            parameters => parameters
                .Add(shown => shown.Snapshot, reported)
                .Add(shown => shown.FocusNode, cluster));
        Assert.Equal(
            "Storage, standby",
            inspector.FindAll(".topology-beneath li")
                .Single(item => item.QuerySelector(".beneath-open")!.TextContent == s_standby)
                .QuerySelector(".kind")!.TextContent);

        // The second store takes over in its original slot.
        IRenderedComponent<TopologyGraph> switched =
            Drawn(Mapped(busy: false, standing: (s_standby, s_primary)));
        AssertRibbon(switched, s_standby, "A", "Active");
        AssertRibbon(switched, s_primary, "P", "Passive");
        Assert.Equal("Storage, primary", Kind(switched, s_standby));
        Assert.Equal("Storage, standby", Kind(switched, s_primary));
        foreach (string store in new[] { s_primary, s_standby })
        {
            Assert.Equal(Across(canvas, store), Across(switched, store));
            Assert.Equal(Down(canvas, store), Down(switched, store));
        }
    }

    [Fact]
    public void TheWitnessHasItsOwnRibbonAndHoldsNoCopy()
    {
        string witness = s_names.WithRole("witness");
        IRenderedComponent<TopologyGraph> canvas =
            Drawn(Mapped(busy: false, witness: true));
        AssertRibbon(canvas, witness, "W", "Witness");
        Assert.Equal(Down(canvas, s_primary), Down(canvas, witness));
        Assert.NotEqual(Across(canvas, s_primary), Across(canvas, witness));
    }

    private static void AssertRibbon(
        IRenderedComponent<TopologyGraph> canvas, string name, string letter, string role)
    {
        IElement node = Node(canvas, name);
        IElement badge = Assert.Single(node.QuerySelectorAll(".storage-badge"));
        Assert.NotNull(badge.QuerySelector("path"));
        Assert.Null(badge.QuerySelector("rect"));
        Assert.Equal(letter, badge.QuerySelector("text")!.TextContent);
        Assert.Contains(role, node.QuerySelector("title")!.TextContent, StringComparison.Ordinal);
    }

    // The test cluster's map, read through the runtime as a surface reads a
    // publication: five nodes by their roles and three relations — the
    // receiving node handing work to the sending one through Xmip Storage,
    // the primary copying to its standby, the operation line — quiet, every
    // line configured, nothing passed, or busy; where `standing` names them,
    // the Storage node reporting itself the primary and the one reporting
    // itself its standby.
    private static TopologySnapshot Mapped(
        bool busy, (string Primary, string Standby)? standing = null, bool witness = false)
    {
        string origin = busy ? "both" : "configured";
        string? Stands(string name) =>
            standing is { } said
                ? name == said.Primary ? "primary" : name == said.Standby ? "standby" : null
                : null;
        string text = $"node = \"{s_names.Scope}\"\n[topology]\nsource = \"drawn for the test\"\n"
            + "[[topology.nodes]]\nid = \"cluster\"\nkind = \"cluster\"\n"
            + $"label = \"{s_names.Name}\"\nscope = \"{s_names.Scope}\"\n"
            + Thing(s_receiver, null) + Thing(s_primary, 0, Stands(s_primary))
            + Thing(s_standby, 1, Stands(s_standby))
            + Thing(s_sender, null) + Thing(s_operator, null)
            + (witness ? Thing(s_names.WithRole("witness"), null) : string.Empty)
            + Link("hands", s_receiver, s_sender, TopologyRelation.HandsWorkTo, origin, busy)
            + Link("copies", s_primary, s_standby, TopologyRelation.CopiesTo, origin, busy)
            + Link(
                "operates",
                s_operator,
                s_receiver,
                TopologyRelation.OperatesAndMonitors,
                origin,
                busy)
            + (busy
                ? Link("seen", s_receiver, s_sender, TopologyRelation.Traffic, "observed", busy)
                : string.Empty);

        Assert.True(
            RuntimeLibrary.Rules.Publications.TryRead(
                text, out Publication? published, out string? refusal),
            refusal);
        Assert.NotNull(published.Topology);

        return published.Topology;
    }

    private static string Thing(string name, int? place, string? standing = null) =>
        $"[[topology.nodes]]\nid = \"node/{name}\"\nparent = \"cluster\"\nlabel = \"{name}\"\n"
        + $"kind = \"node\"\nscope = \"{s_names.Scope}/node/{name}\"\n"
        + $"roles = \"{Declared(name)}\"\n"
        + (place is { } at ? $"place = {at}\n" : string.Empty)
        + (standing is { } stands ? $"standing = \"{stands}\"\n" : string.Empty);

    private static string Link(
        string id, string from, string to, TopologyRelation relation, string origin, bool busy) =>
        $"[[topology.links]]\nid = \"{id}\"\nfrom = \"node/{from}\"\nto = \"node/{to}\"\n"
        + $"relation = \"{English.Word(relation)}\"\norigin = \"{origin}\"\n"
        + (busy ? "volume = 48213\nrate = 310.0\n" : string.Empty)
        + $"evidence = \"{id} {from}\"\n";

    // What the test cluster says a node declares.
    private static string Declared(string node) =>
        s_names.Roles[s_names.Nodes.ToList().IndexOf(node)];

    // Where a place in the unit square stands on the canvas, as the canvas
    // scales this sparse map: across from 78 to 922, down from 110 to 330.
    private static string Scaled(double x, double y) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"translate({78D + (x * 844D):0.##} {110D + (y * 220D):0.##})");

    private IRenderedComponent<TopologyGraph> Drawn(TopologySnapshot drawing) =>
        Render<TopologyGraph>(parameters => parameters
            .Add(graph => graph.Snapshot, drawing)
            .Add(graph => graph.FocusId, "cluster"));

    private static IElement Node(IRenderedComponent<TopologyGraph> canvas, string label) =>
        canvas.FindAll("g.topology-node")
            .Single(node => node.QuerySelector(".node-label")!.TextContent == label);

    // What a box says beneath its label.
    private static string Kind(IRenderedComponent<TopologyGraph> canvas, string label) =>
        Node(canvas, label).QuerySelector(".node-kind")!.TextContent;

    private static IElement Line(IRenderedComponent<TopologyGraph> canvas, string id) =>
        canvas.FindAll("g.topology-link")
            .Single(group => group.QuerySelector("path.link-line")!.Id!
                .StartsWith($"topology-{id}-", StringComparison.Ordinal));

    private static List<string?> Transforms(IRenderedComponent<TopologyGraph> canvas) =>
        [.. canvas.FindAll("g.topology-node").Select(node => node.GetAttribute("transform"))];

    private static double Across(IRenderedComponent<TopologyGraph> canvas, string label) =>
        Coordinate(canvas, label, 0);

    private static double Down(IRenderedComponent<TopologyGraph> canvas, string label) =>
        Coordinate(canvas, label, 1);

    private static double Coordinate(
        IRenderedComponent<TopologyGraph> canvas, string label, int which)
    {
        string inside = Node(canvas, label).GetAttribute("transform")!["translate(".Length..];

        return double.Parse(inside.TrimEnd(')').Split(' ')[which], CultureInfo.InvariantCulture);
    }
}
