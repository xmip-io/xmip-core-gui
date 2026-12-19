using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The topology the owner asked for on 2026-09-19 — cluster, nodes, receive,
/// process, send — rendered over the surface library's cluster fixture. It
/// opens on the cluster's nodes and the handoffs between them; every node is
/// a link, and the drill is in the address, cluster to node to stage to
/// endpoint; every link says what passes over it, a path configured and never
/// used as plainly as a used one. The owner, 2026-09-25: *Topology does not
/// work, one can't drill down to nodes*; *even when testing, the topology
/// does not show configured traffic or its usage*. How the same cluster reads
/// in the other two views is <see cref="ClusterViewsTest"/>.
/// </summary>
public sealed class ClusterTopologyTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_nodes = $"{s_names.Scope}/node";

    /// <summary>The fixture's three nodes as the canvas draws them: in the
    /// order its snapshot holds them, where each stands the runtime's layout
    /// and never a sort of the labels (ADR-0052, amendment 2026-11-13).</summary>
    private static readonly string[] s_drawn = [s_receiver, s_processor, s_sender];

    public ClusterTopologyTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void TheTopologyOpensOnTheClustersNodesAndTheHandoffsBetweenThem()
    {
        IRenderedComponent<Topology> page = Render<Topology>();

        Assert.Equal([.. s_drawn, "party-x", "party-x"], Labels(page));
        Assert.Equal(
            ["node", "node", "node", "party", "party"],
            page.FindAll("g.topology-node .node-kind").Select(kind => kind.TextContent));

        // Receiving to work processing and work processing to sending: the links run
        // between stages, and are drawn between the nodes that hold them while
        // the stages are closed; the Party sends into the receiving node, and
        // the work processing and the sending node deliver to it.
        IReadOnlyList<IElement> links = page.FindAll("g.topology-link");
        Assert.Equal(5, links.Count);
        Assert.All(links, link => Assert.Contains("send-receive", link.ClassName ?? string.Empty,
            StringComparison.Ordinal));
        Assert.Contains(links, link => (link.ClassName ?? string.Empty).Contains(
            "stressed", StringComparison.Ordinal));
    }

    [Fact]
    public void TheTopSaysNeitherWhenNorTheClustersNameAndHasNoTrail()
    {
        // The owner, 2026-12-08: *I want '0s ago' and [the cluster's name] gone from Topology.
        // The 0s ago says nothing more than the status bar* (ADR-0052,
        // amendment 2026-12-08): the status bar says both.
        IRenderedComponent<Topology> page = Render<Topology>();

        Assert.Empty(page.FindAll(".topology-time"));
        Assert.Empty(page.FindAll(".topology-trail"));
        Assert.DoesNotContain(
            page.FindAll("nav:not(.cluster-chooser) a"),
            link => link.TextContent.Trim() == s_names.Name);
    }

    [Fact]
    public void EveryNodeOnTheCanvasLinksToItsDrill()
    {
        IRenderedComponent<Topology> page = Render<Topology>();

        Assert.Equal(
            [
                .. s_drawn.Select(name => ScopeLink.TopologyAt($"node/{name}")),
                ScopeLink.TopologyAt("party/sending/party-x"),
                ScopeLink.TopologyAt("party/receiving/party-x"),
            ],
            Hrefs(page));

        // And beside the canvas, each with the same scope in the other views.
        IElement received = page.FindAll(".topology-beneath li").Single(item =>
            item.QuerySelector(".beneath-open")?.TextContent == s_receiver);
        Assert.Equal(
            [
                ScopeLink.TopologyAt($"node/{s_receiver}"),
                ScopeLink.Configuration($"{s_nodes}/{s_receiver}"),
                ScopeLink.Monitor($"{s_nodes}/{s_receiver}"),
            ],
            received.QuerySelectorAll("a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public void TheDrillGoesFromClusterToNodeToStageToEndpointByAddress()
    {
        Address(ScopeLink.TopologyAt($"node/{s_receiver}"));
        IRenderedComponent<Topology> node = Render<Topology>();
        Assert.Contains("receive", Labels(node));
        Assert.DoesNotContain("process", Labels(node));
        // Drilled, the way back up starts at the view's own name, never the
        // cluster's (ADR-0052, amendment 2026-12-08).
        Assert.Equal(["Topology", s_receiver], Trail(node));

        Address(ScopeLink.TopologyAt($"node/{s_receiver}/receive"));
        IRenderedComponent<Topology> stage = Render<Topology>();
        Assert.Contains("file", Labels(stage));
        Assert.Contains("tcp", Labels(stage));
        Assert.Equal(["Topology", s_receiver, "receive"], Trail(stage));
        IElement top = stage.FindAll(".topology-trail a")[0];
        Assert.Equal(ScopeLink.Topology(), top.GetAttribute("href"));
        Assert.Equal(Topology.TopSaid, top.GetAttribute("title"));
        Assert.Equal(
            ScopeLink.TopologyAt($"node/{s_receiver}"),
            stage.FindAll(".topology-trail a")[1].GetAttribute("href"));

        // An endpoint has nothing beneath it: it ends at its configuration.
        Assert.Contains(
            ScopeLink.Configuration($"{s_nodes}/{s_receiver}/ReceiveLocation/tcp"), Hrefs(stage));
    }

    [Fact]
    public void ConfiguredAndObservedTrafficAreBothDrawnAndSaidOnTheLine()
    {
        IRenderedComponent<Topology> cluster = Render<Topology>();
        const string Used = "6 · 1.5/s";
        const string Idle = "configured · no traffic observed";
        const string Both = "configured and observed";

        // Legacy publications do not identify their counters as Journeys.
        // Their counts remain available in Details; the rate is unavailable.
        Assert.Equal(
            ["–", "–", "–", "–", "–"],
            cluster.FindAll("g.topology-link .link-figure")
                .Select(figure => figure.TextContent.Trim()));
        Assert.Contains(cluster.FindAll("g.topology-link > title"), title =>
            title.TextContent.Contains(Idle, StringComparison.Ordinal));

        // Within the cluster, every path and what it carried — the work processing
        // node's own process to its send stage is configured and has carried
        // nothing.
        List<(string Ends, string Figure, string Origin)> traffic =
        [
            .. cluster.FindAll(".topology-traffic li").Select(item => (
                item.QuerySelector(".ends")?.TextContent ?? string.Empty,
                item.QuerySelector(".figure")?.TextContent ?? string.Empty,
                item.QuerySelector(".origin")?.TextContent ?? string.Empty)),
        ];
        Assert.Equal(
            [
                ($"{s_receiver}/receive → {s_processor}/process", Used, Both),
                ($"{s_processor}/process → {s_processor}/send", Idle, "configured"),
                ($"{s_processor}/process → {s_sender}/send", Used, Both),
                ($"party-x → {s_receiver}/receive", Used, Both),
                ($"{s_processor}/send → party-x", Idle, "configured"),
                ($"{s_sender}/send → party-x", Used, Both),
            ],
            traffic);

        // Opened, the work processing node draws the configured links — between its two stages,
        // and from its send stage to the Party — subdued by their class and
        // saying so on themselves, beside the two used ones that reach its
        // process stage from the rest of the cluster.
        Address(ScopeLink.TopologyAt($"node/{s_processor}"));
        IReadOnlyList<IElement> links = Render<Topology>().FindAll("g.topology-link");
        Assert.Equal(4, links.Count);
        IReadOnlyList<IElement> idle = [.. links.Where(link =>
            (link.ClassName ?? string.Empty).Split(' ').Contains("configured"))];
        Assert.Equal(2, idle.Count);
        Assert.All(idle, link =>
        {
            Assert.Equal("–", link.QuerySelector(".link-figure")?.TextContent.Trim());
            string? explanation = link.QuerySelector("title")?.TextContent;
            Assert.Contains(Idle, explanation, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Open at a node, the canvas is that node and what is beneath it — its
    /// frame, its stages — and nothing beside it. Traffic that leaves it runs
    /// to one marker that says it is outside, and the inspector says the same
    /// ends. Until 2026-09-25 the cluster's box stood beside the work processing
    /// node's stages and the other nodes' traffic was drawn into it.
    /// </summary>
    [Fact]
    public void AnOpenNodeShowsItselfAndItsChildrenAndTrafficLeavingItGoesOutside()
    {
        Address(ScopeLink.TopologyAt($"node/{s_processor}"));
        IRenderedComponent<Topology> opened = Render<Topology>();

        Assert.Equal(["process", "send"], Labels(opened));
        Assert.Contains(s_processor, opened.Find("g.topology-focus .focus-label").TextContent,
            StringComparison.Ordinal);

        IElement outside = opened.Find("g.topology-outside");
        Assert.Equal("outside", outside.QuerySelector(".node-label")?.TextContent);
        Assert.Equal($"beyond {s_processor}", outside.QuerySelector(".node-kind")?.TextContent);

        Assert.Equal(
            ["outside → process", "process → send", "process → outside", "send → outside"],
            opened.FindAll(".topology-traffic li .ends").Select(ends => ends.TextContent));

        // The cluster open at its root sends nothing outside it, and says so by
        // drawing no marker.
        Address(ScopeLink.Topology());
        Assert.Empty(Render<Topology>().FindAll("g.topology-outside"));
    }

    /// <summary>
    /// The owner, 2026-09-29: *Something is sending streams to a Xmip Node. A
    /// Xmip Node sends streams to somethings.* The Party that sends stands
    /// left of the node it sends into, the one delivered to right of the nodes
    /// that deliver to it; opened, a Party is drawn where it stands, selected,
    /// and the inspector lists the transports it uses and their state.
    /// </summary>
    [Fact]
    public void APartySendsFromTheLeftIsDeliveredToOnTheRightAndOpensToItsTransports()
    {
        IRenderedComponent<Topology> cluster = Render<Topology>();
        Dictionary<string, double> x = cluster.FindAll("a.topology-node-link").ToDictionary(
            link => link.GetAttribute("href") ?? string.Empty,
            link => Across(link.QuerySelector("g.topology-node")?.GetAttribute("transform")));

        double sender = x[ScopeLink.TopologyAt("party/sending/party-x")];
        double receiver = x[ScopeLink.TopologyAt("party/receiving/party-x")];
        double receiving = x[ScopeLink.TopologyAt($"node/{s_receiver}")];
        double processing = x[ScopeLink.TopologyAt($"node/{s_processor}")];
        double sending = x[ScopeLink.TopologyAt($"node/{s_sender}")];
        Assert.True(sender < receiving, "the sender stands left");
        Assert.True(receiving < processing);
        Assert.True(processing < sending);
        Assert.True(receiver > sending, "the receiver stands right");

        Address(ScopeLink.TopologyAt("party/receiving/party-x"));
        IRenderedComponent<Topology> party = Render<Topology>();

        Assert.Equal([.. s_drawn, "party-x", "party-x"], Labels(party));
        IElement selected = party.Find("g.topology-node.selected");
        Assert.Equal("party", selected.QuerySelector(".node-kind")?.TextContent);
        Assert.Equal("party-x", party.Find(".topology-inspector h2").TextContent);
        Assert.Equal(
            [$"{s_processor} · send", $"{s_sender} · send"],
            party.FindAll(".topology-inspector h4.topology-facing").Select(h => h.TextContent));
        List<string> transports =
        [
            .. party.FindAll(".topology-transports li .beneath-open")
                .Select(item => item.TextContent),
        ];
        Assert.Equal(["tcp", "file"], transports);
        Assert.Contains(
            party.FindAll(".topology-transports a"),
            link => link.GetAttribute("href")
                == ScopeLink.Monitor($"{s_nodes}/{s_sender}/SendPort/tcp"));
    }

    /// <summary>
    /// A relationship is not the mouse's alone: every line on the canvas is a
    /// button in the tab order, named for its ends and taken by Enter, and
    /// the inspector's Traffic list selects the same lines as text.
    /// </summary>
    [Fact]
    public void ARelationshipIsSelectedFromTheKeyboardAndFromTheTrafficList()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        IReadOnlyList<IElement> lines = page.FindAll("g.topology-link path.link-hit");

        Assert.NotEmpty(lines);
        Assert.All(lines, line =>
        {
            Assert.Equal("0", line.GetAttribute("tabindex"));
            Assert.Equal("button", line.GetAttribute("role"));
            string named = line.GetAttribute("aria-label") ?? string.Empty;
            Assert.StartsWith("Select ", named, StringComparison.Ordinal);
            Assert.Contains(" from ", named, StringComparison.Ordinal);
            Assert.Contains(" to ", named, StringComparison.Ordinal);
        });
        Assert.DoesNotContain(Terms(page), term => term == "Protocol");

        lines[0].KeyDown(new KeyboardEventArgs { Key = "Tab" });
        Assert.DoesNotContain(Terms(page), term => term == "Protocol");

        page.FindAll("g.topology-link path.link-hit")[0]
            .KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Contains(Terms(page), term => term == "Protocol");

        page.FindAll(".topology-traffic li button.ends")[1].Click();
        IElement pressed = Assert.Single(
            page.FindAll(".topology-traffic button.ends"),
            ends => ends.GetAttribute("aria-pressed") == "true");
        Assert.Equal(
            page.FindAll(".topology-traffic li button.ends")[1].TextContent,
            pressed.TextContent);
    }

    [Fact]
    public void TheTopologyStandsStillWhereVisualizeIntegrationIsOffAndHoldsNoButton()
    {
        // The owner, 2026-12-08: *More actions shall go to settings. For
        // example 'Pause Movement'*, then *Under settings, the option
        // Movement has to change, Visualize Integration, On or Off*. The
        // frame hands the choice down (Themed, Choices.VisualizeIntegration;
        // SettingsTest), and the view has no button of its own; On where
        // nothing is handed down.
        IRenderedComponent<Topology> moving = Render<Topology>();
        Assert.DoesNotContain(moving.FindAll("button"), Moves);
        Assert.DoesNotContain("paused", moving.Find("div.topology-canvas").ClassList);

        IRenderedComponent<CascadingValue<VisualizeIntegration>> paused =
            Render<CascadingValue<VisualizeIntegration>>(parameters => parameters
                .Add(cascade => cascade.Value, VisualizeIntegration.Off)
                .AddChildContent<Topology>());
        Assert.Contains("paused", paused.Find("div.topology-canvas").ClassList);
        Assert.Empty(paused.FindAll("animateMotion"));
        Assert.DoesNotContain(paused.FindAll("button"), Moves);
    }

    // A button that would stop or start the movement: Settings holds that.
    private static bool Moves(IElement button)
    {
        string said = $"{button.TextContent} {button.GetAttribute("aria-label")}";
        return said.Contains("pause", StringComparison.OrdinalIgnoreCase)
            || said.Contains("movement", StringComparison.OrdinalIgnoreCase);
    }

    private void Address(string uri)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
    }

    private static List<string> Labels(IRenderedComponent<Topology> page)
    {
        return [.. page.FindAll("g.topology-node .node-label").Select(label => label.TextContent)];
    }

    private static List<string?> Hrefs(IRenderedComponent<Topology> page)
    {
        return [.. page.FindAll("a.topology-node-link").Select(link => link.GetAttribute("href"))];
    }

    /// <summary>The terms the inspector's lists define, as rendered now.</summary>
    private static List<string> Terms(IRenderedComponent<Topology> page)
    {
        return [.. page.FindAll(".topology-inspector dt").Select(term => term.TextContent)];
    }

    private static double Across(string? transform)
    {
        string inside = (transform ?? "translate(0 0)")["translate(".Length..].TrimEnd(')');

        return double.Parse(
            inside.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static List<string> Trail(IRenderedComponent<Topology> page)
    {
        return [.. page.FindAll(".topology-trail a").Select(link => link.TextContent)];
    }
}
