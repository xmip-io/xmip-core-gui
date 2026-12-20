using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// From whichever view the operator starts, a scope that is not fine leads,
/// one link at a time, to the leaf that explains it and that leaf's record;
/// and every number on the Monitor is the one its source published for what
/// the card or row says it counts. The owner, 2026-09-26: *drill-down does
/// not work and datapoints are wrong*, *the operation web is not drillable
/// and has too many headers*, and *it is all about solving the problem*.
/// Rendered over the surface library's cluster fixture, whose worst leaf is
/// the sending node's tcp/json Send Location.
/// </summary>
public sealed class MonitorDrillTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_leaf = $"{s_names.Scope}/node/{s_sender}/SendPort/tcp/json";

    public MonitorDrillTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void HistoryHasNoImplicitPeriodAndAnExplicitChoiceStaysInTheAddress()
    {
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        IRenderedComponent<Cluster> page = Render<Cluster>();
        Assert.Null(page.Instance.AskedHistoryPeriod);
        AngleSharp.Dom.IElement selector =
            Assert.Single(page.FindAll("#process-history-period"));
        AngleSharp.Dom.IElement card = page.FindAll(".stage-card")[1];
        Assert.Equal("Work Process", card.QuerySelector(".name")!.TextContent.Trim());
        Assert.Null(card.QuerySelector(".why-line"));
        Assert.Same(selector, card.LastElementChild!.QuerySelector("select"));
        Assert.Null(card.QuerySelector("button select"));
        selector.Change("all");
        page.WaitForAssertion(() =>
        {
            Assert.Contains("history=all", navigation.Uri, StringComparison.Ordinal);
            Assert.Equal("all", page.Instance.AskedHistoryPeriod);
            Assert.Equal("all", page.Find("#process-history-period").GetAttribute("value"));
            Assert.Equal("false", page.FindAll(".stage")[1].GetAttribute("aria-pressed"));
            Assert.Contains("completed", page.Find(".lifecycle-completed").TextContent,
                StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AStageCardCountsItsOwnStageAndItsLocations()
    {
        // Until 2026-09-26 a card summed the cluster and called every leaf
        // beneath its stage, each contract and identity step, configured.
        // Until 2026-11-11 the middle card was titled Process and called a
        // Subscription a work process.
        IRenderedComponent<Cluster> page = Render<Cluster>();
        List<(string Name, string Value, string Items)> cards =
        [
            .. page.FindAll("section.stages .stage").Select(card => (
                card.QuerySelector(".name")?.TextContent.Trim() ?? string.Empty,
                card.QuerySelector(".value")?.TextContent ?? string.Empty,
                card.QuerySelector(".items")?.TextContent ?? string.Empty)),
        ];

        Assert.Equal(["Receive", "Work Process", "Send"], cards.Select(card => card.Name));
        Assert.Equal("–", cards[0].Value.Trim());
        Assert.StartsWith("Receive Location ×2 ", cards[0].Items, StringComparison.Ordinal);
        Assert.Equal("Unavailable active", cards[1].Value.Trim());
        Assert.StartsWith("Subscription ×1 ", cards[1].Items, StringComparison.Ordinal);
        Assert.Equal("–", cards[2].Value.Trim());
        Assert.Equal(["Total: 6 streams", "Total: not published streams"],
            page.FindAll("section.stages .value")
                .Where((_, place) => place != 1)
                .Select(value => value.GetAttribute("title")!.Split(';')[0]));
        // A Subscription routes to a Send Port, never a Send Location
        // (ADR-0027, amendment 2026-11-11).
        Assert.StartsWith("Send Port ×2 ", cards[2].Items, StringComparison.Ordinal);
    }

    [Fact]
    public void ReceiveAndSendAddReadablePayloadBytesAlongsideTheirCounts()
    {
        using TestFolder folder = new("monitor-bytes");
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        string path = folder.Inside("bytes.xmip");
        string receiver = s_names.WithRole("receiving");
        File.WriteAllText(path, File.ReadAllText(fixture) + $"""

            [[counts]]
            counted = "bytes"
            value = 1230000
            scope = "{s_names.Scope}/node/{receiver}/ReceiveLocation"
            [[counts]]
            counted = "bytes"
            value = 2000000
            scope = "{s_names.Scope}/node/{s_sender}/SendPort"
            [[counts]]
            counted = "messages"
            value = 24
            scope = "{s_names.Scope}/node/{receiver}/ReceiveLocation"
            [[counts]]
            counted = "streams"
            value = 3
            scope = "{s_names.Scope}/node/{s_sender}/SendPort"
            """);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(path)));

        IRenderedComponent<Cluster> page = Render<Cluster>();
        Assert.Equal(2, page.FindAll(".byte-throughput").Count);
        Assert.All(page.FindAll(".byte-throughput"), value =>
            Assert.Contains("rate pending", value.TextContent));
        Assert.Contains("1230000", page.FindAll(".byte-throughput")[0].GetAttribute("title"));
        Assert.Contains("24 messages",
            page.FindAll(".secondary-throughput")[0].GetAttribute("title"));
        Assert.Contains("3 streams",
            page.FindAll("section.stages .value")[2].GetAttribute("title"));
        Assert.Contains("5 messages",
            page.FindAll(".secondary-throughput")[1].GetAttribute("title"));
        Assert.Equal(["–", "Unavailable active", "–"],
            page.FindAll("section.stages .value").Select(value => value.TextContent.Trim()));
    }

    [Fact]
    public void TheDrillStartsAtTheClusterAndEachRowIsTheNextAddress()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();

        // One cluster, named once: no "cluster" crumb above it, and the rows
        // are what is beneath it rather than the cluster alone.
        Assert.Equal([s_names.Name], Crumbs(page));
        Assert.Equal(s_names.Name, page.Find("section.drill .branch .label").TextContent.Trim());
        Assert.Equal(
            [ScopeLink.Monitor($"{s_names.Scope}/node")],
            page.FindAll("section.drill a.branch").Select(row => row.GetAttribute("href")));
    }

    [Fact]
    public void TheWorstRowAtEveryLevelLeadsToTheLeafAndTheLeafShowsItsRecord()
    {
        string at = s_names.Scope;

        for (int step = 0; step < 8; step++)
        {
            Address(ScopeLink.Monitor(at));
            IRenderedComponent<Cluster> page = Render<Cluster>();
            string? next = page.FindAll("section.drill a.branch")
                .Select(row => row.GetAttribute("href"))
                .FirstOrDefault();

            if (next is null)
            {
                break;
            }

            at = Uri.UnescapeDataString(next["/monitor?scope=".Length..]);
        }

        Assert.Equal(s_leaf, at);
        Address(ScopeLink.Monitor(s_leaf));
        IRenderedComponent<Cluster> bottom = Render<Cluster>();
        AngleSharp.Dom.IElement record = bottom.Find("section.drill .drill-leaf");
        Assert.Contains(
            "2/3 rounds passed, 1 failed", record.TextContent, StringComparison.Ordinal);
        Assert.Contains("severity 40", record.TextContent, StringComparison.Ordinal);
        // A kind's crumb reads by its title (ScopeIndex.Label; ADR-0027,
        // amendment 2026-12-09): until 2026-11-11 a stage's said the word,
        // send, and until 2026-12-09 the stage's title, Send.
        Assert.Equal(
            [s_names.Name, s_sender, "Send Port", "tcp", "json"], Crumbs(bottom));
    }

    [Fact]
    public void TheClustersWhyIsOneClickFromTheLeaf()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();
        AngleSharp.Dom.IElement why = page.Find("section.cluster .why a.leaf");

        Assert.Equal(ScopeLink.Monitor(s_leaf), why.GetAttribute("href"));
        Assert.Equal($"node/{s_sender}/SendPort/tcp/json", why.TextContent);

        // The leaf's mood says what it means as its tooltip, the runtime's
        // words (observe::Health::meaning).
        AngleSharp.Dom.IElement mood = page.Find("section.cluster .why .mood");
        string meaning = English.Meaning(English.MoodOf(mood.TextContent));
        Assert.NotEmpty(meaning);
        Assert.Equal(meaning, mood.GetAttribute("title"));
    }

    [Fact]
    public void AMoodThatChangesNeverMovesTheView()
    {
        // The owner, 2026-12-05: *When it bursts to something else than
        // 'Fine' it is not fine. It juggles the view*. The top line and each transport
        // stage card hold the why's place whatever the mood; the stylesheet
        // keeps it one line of one height (StylesheetTest), so the leaf and
        // the evidence, cut there, are whole in their tooltips.
        IRenderedComponent<Cluster> page = Render<Cluster>();

        Assert.Single(
            page.Find("section.cluster").Children,
            child => child.ClassList.Contains("why-line"));
        Assert.All(
            page.FindAll("section.stages .stage").Where((_, index) => index != 1),
            card => Assert.Single(card.Children, child => child.ClassList.Contains("why-line")));

        AngleSharp.Dom.IElement leaf = page.Find("section.cluster .why-line .why .leaf");
        Assert.Equal(leaf.TextContent, leaf.GetAttribute("title"));
        AngleSharp.Dom.IElement evidence = page.Find("section.cluster .why-line .why .evidence");
        Assert.NotEmpty(evidence.TextContent);
        Assert.Equal(evidence.TextContent, evidence.GetAttribute("title"));
    }

    [Fact]
    public void ANeedsAttentionRowAndANodeRowAreLinksIntoTheDrill()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();
        // The fixture's three nodes.
        string[] nodes =
            [s_names.WithRole("receiving"), s_names.WithRole("work-processing"), s_sender];

        Assert.Contains(
            ScopeLink.Monitor(s_leaf),
            page.FindAll("section.list .row a.scope").Select(link => link.GetAttribute("href")));
        // By name.
        Assert.Equal(
            [
                .. nodes
                    .Order(StringComparer.Ordinal)
                    .Select(name => ScopeLink.Monitor($"{s_names.Scope}/node/{name}")),
            ],
            page.FindAll("section.nodes .row a.scope").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public void TheTopologysOpenNodeNamesItsProblemAndLinksToIt()
    {
        Address(ScopeLink.TopologyAt($"node/{s_sender}"));

        AngleSharp.Dom.IElement problem =
            Render<Topology>().Find("aside.topology-inspector dd .why a.leaf");

        Assert.Equal(ScopeLink.Monitor(s_leaf), problem.GetAttribute("href"));
    }

    [Fact]
    public void ALocationsOwnVerdictStandsAboveWhatIsBeneathIt()
    {
        // 2026-09-26: the drill's last step at a Done Send Location showed
        // only its fine identity step, and the cause was gone.
        using TestFolder folder = new("own");
        string path = folder.Inside("own.xmip");
        string location = $"{s_names.Scope}/node/{s_sender}/SendPort/dns/regex";
        File.WriteAllText(path, $"""
            node = "{s_names.Scope}"
            [[records]]
            scope = "{location}"
            state = "done"
            severity = 90
            evidence = "no port was free"
            [[records]]
            scope = "{location}/identity"
            state = "fine"
            """);
        using BunitContext own = new();
        own.Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(path)));
        own.Services.AddSingleton(_ =>
            new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        own.Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        own.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        own.Services.GetRequiredService<NavigationManager>()
            .NavigateTo(ScopeLink.Monitor(location));

        IRenderedComponent<Cluster> page = own.Render<Cluster>();

        Assert.Contains(
            "no port was free",
            page.Find("section.drill .drill-leaf").TextContent,
            StringComparison.Ordinal);
        Assert.Single(page.FindAll("section.drill a.branch"));
    }

    [Fact]
    public void EveryViewHasItsFilterAndTheLoadedClusterCloseControl()
    {
        // Until 2026-09-26 each view had a bar of its own under the navigation
        // that named the view a second time; until 2026-11-25 a run line stood
        // above the filter, saying what the status bar says now. The loaded
        // cluster keeps its close control even when it is the only one.
        foreach (IRenderedComponent<IComponent> page in
            (IRenderedComponent<IComponent>[])
                [Render<Cluster>(), Render<Configuration>(), Render<Topology>()])
        {
            Assert.Empty(page.FindAll("header.bar"));
            Assert.Single(page.FindAll("nav.cluster-chooser .cluster-close"));
            Assert.Single(page.FindAll(".scope-filter"));
        }
    }

    private void Address(string uri)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
    }

    private static List<string> Crumbs(IRenderedComponent<Cluster> page)
    {
        return [.. page.FindAll("nav.crumbs a.crumb-btn").Select(crumb => crumb.TextContent)];
    }
}
