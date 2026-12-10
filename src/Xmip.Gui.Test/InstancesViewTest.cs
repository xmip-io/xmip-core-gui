using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Instances view (runtime-model.md section 22; ADR-0066, amendment
/// 2026-11-25): over a publication of the test cluster whose work processing node
/// runs Order in parts — one Instance waiting for the rest of its order, its
/// Message received at OrdersIn on the receiving node, one failed by a
/// Message that waits in its queue — and whose receiving node runs Returns;
/// and over one whose sending node runs the Send Location BillingHttps of the
/// Send Port Billing (ADR-0066, amendment 2026-12-09). Each Work Process
/// with its Instances and the Messages that failed in its queue, each
/// Instance named by its complete Xmip URI, every step a link; the drill
/// to a node, to a Port and a Definition by a step of a URI, and to one
/// Instance with its values and history of Messages; a failed Journey's
/// Resume and Dismiss on the one action bar, declined by the snapshot,
/// which is never acted on (ADR-0014, amendment 2026-11-13), each in the
/// host's audit as <c>journey.resume</c> or <c>journey.dismiss</c>; grayed
/// for an Observer.
/// </summary>
public sealed class InstancesViewTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");

    /// <summary>The work processing node's address, escaped for a query.</summary>
    private static readonly string s_atProcessor =
        Uri.EscapeDataString($"{s_names.Scope}/node/{s_processor}");

    private readonly TestFolder _place = new("gui-instances");

    public InstancesViewTest()
    {
        string snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(
            snapshot,
            $"node = \"{s_names.Scope}\"\n"
            + $"[[work_process_instances]]\nnode = \"{s_names.Scope}/node/{s_processor}\"\n"
            + "work_process = \"Order in parts\"\nfailed_count = 1\n"
            + Instance("i-1", "state = \"waiting\"\nwaits_for = \"message or time\"\n"
                + "until_unix_nanos = 9000000000\ncorrelations = [[\"Order\", \"A-1001\"]]\n"
                + "values = [[\"Ordered\", \"3\"], [\"Delivered\", \"1\"]]\n"
                + "started_unix_nanos = 1000000000\n")
            + "[[work_process_instances.instances.history]]\nat_unix_nanos = 1000000000\n"
            + "what = \"started\"\nmessage = \"m-1\"\njourney = \"j-0\"\n"
            + Hop("received", s_receiver, "OrdersIn", 900000000, "Orders")
            + Hop("work-processed", s_processor, "Order in parts", 1000000000)
            + Instance("i-2", "state = \"failed\"\ncode = \"offline\"\n"
                + "reason = \"the unit cannot reach its stock\"\nfailed_by = \"j-1\"\n"
                + "started_unix_nanos = 3000000000\nstopped_unix_nanos = 4000000000\n")
            + "[[work_process_instances.failed]]\njourney = \"j-1\"\nsequence = 7\n"
            + "reason = \"Order in parts threw offline\"\n"
            + $"[[work_process_instances]]\nnode = \"{s_names.Scope}/node/{s_receiver}\"\n"
            + "work_process = \"Returns\"\nfailed_count = 0\n"
            + Instance("i-3", "state = \"completed\"\nstarted_unix_nanos = 2000000000\n"
                + "stopped_unix_nanos = 6000000000\n"));
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(snapshot)));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
    }

    private string Audited => _place.Inside("audit");

    private static string Instance(string id, string rest)
    {
        return $"[[work_process_instances.instances]]\ninstance = \"{id}\"\n{rest}"
            + "updated_unix_nanos = 5000000000\n";
    }

    // One step of the Instance written last: what, on which node, by which
    // Definition — a Location's for its Port, `port` — when.
    private static string Hop(
        string step, string node, string definition, long at, string port = "")
    {
        return $"[[work_process_instances.instances.path]]\nstep = \"{step}\"\n"
            + $"node = \"{s_names.Scope}/node/{node}\"\ndefinition = \"{definition}\"\n"
            + $"port = \"{port}\"\nmessage = \"m-1\"\nat_unix_nanos = {at}\n";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<Instances> At(string address, Role role)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<Instances>();
    }

    private static string[] Attribute(IRenderedComponent<Instances> page, string css, string name)
    {
        return [.. page.FindAll(css).Select(element => element.GetAttribute(name) ?? string.Empty)];
    }

    // The steps of the URI that names `instance` in its row, as each is shown.
    private static string[] Steps(IRenderedComponent<Instances> page, string instance)
    {
        return
        [
            .. page.FindAll($"tr.instance-row[data-instance='{instance}'] a.uri-step")
                .Select(step => step.TextContent),
        ];
    }

    // The view a link goes to.
    private IRenderedComponent<Instances> Followed(string? link)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(link ?? string.Empty);
        return Render<Instances>();
    }

    [Fact]
    public void EachWorkProcessListsItsInstancesAndTheMessagesThatFailedInItsQueue()
    {
        IRenderedComponent<Instances> page = At("/instances", Role.Observer);

        Assert.Equal(
            ["Order in parts", "Returns"],
            Attribute(page, "section.work-process", "data-work-process"));
        Assert.Equal(["i-2", "i-3", "i-1"], Attribute(page, "tr.instance-row", "data-instance"));
        // Named by its complete Xmip URI, each step a link with what it is as
        // its tooltip (ADR-0066, amendment 2026-12-09).
        Assert.Equal(
            [s_names.Name, $"node/{s_processor}", "WorkProcess/Order in parts", "Instance/i-2"],
            Steps(page, "i-2"));
        Assert.Equal(
            [s_names.Name, $"node/{s_receiver}", "WorkProcess/Returns", "Instance/i-3"],
            Steps(page, "i-3"));
        Assert.All(
            Attribute(page, "tr.instance-row a.uri-step", "title"),
            title => Assert.NotEqual(string.Empty, title));
        Assert.Equal(
            XmipUri.SchemeSaid, page.Find("tr.instance-row .uri-scheme").GetAttribute("title"));
        Assert.Equal(
            [s_names.Name, $"node/{s_processor}", "WorkProcess/Order in parts"],
            page.FindAll("section.work-process h2 a.uri-step").Take(3)
                .Select(step => step.TextContent));
        Assert.Equal(
            InstanceTable.InstanceSaid, page.Find("table.instance-table th").GetAttribute("title"));
        Assert.Equal(
            ["failed", "completed", "waiting"],
            page.FindAll("tr.instance-row .instance-state").Select(cell => cell.TextContent));
        Assert.Equal(
            "Ordered 3, Delivered 1",
            page.Find("tr.instance-row[data-instance='i-1'] .instance-values").TextContent);
        Assert.Equal(["j-1"], Attribute(page, ".message-failed", "data-journey"));
        Assert.Contains(
            "3 of 3 Instance(s)", page.Find(".subs-count").TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("button.act"));
    }

    [Fact]
    public void InstancesOpenNewestStartedFirstAndEachColumnSortsThemByAClick()
    {
        // ADR-0066, amendment 2026-12-08; the owner: "The instances, sorted by
        // id does not help".
        IRenderedComponent<Instances> page = At("/instances", Role.Observer);
        string[] Rows(IRenderedComponent<Instances> shown) =>
            Attribute(shown, "tr.instance-row", "data-instance");
        IRenderedComponent<Instances> Clicked(IRenderedComponent<Instances> shown, string column)
        {
            string link =
                shown.Find($"th[data-column='{column}'] a").GetAttribute("href") ?? string.Empty;
            Services.GetRequiredService<NavigationManager>().NavigateTo(link);
            return Render<Instances>();
        }

        Assert.Equal(["i-2", "i-3", "i-1"], Rows(page));
        Assert.Equal(
            ["name", "state", "started", "duration"],
            Attribute(page, "th[data-column]", "data-column"));
        Assert.Equal(
            ["none", "none", "descending", "none"],
            Attribute(page, "th[data-column]", "aria-sort"));
        Assert.All(
            Attribute(page, "th[data-column] a", "title"),
            title => Assert.Equal(InstanceTable.SortSaid, title));
        Assert.Equal(
            ("1s", InstanceTable.DurationSaid),
            (page.Find("tr.instance-row .instance-duration").TextContent,
                page.Find("tr.instance-row .instance-duration").GetAttribute("title")));

        IRenderedComponent<Instances> byName = Clicked(page, "name");
        Assert.Equal(["i-1", "i-2", "i-3"], Rows(byName));
        Assert.Equal("ascending", byName.Find("th[data-column='name']").GetAttribute("aria-sort"));
        Assert.Equal(["i-3", "i-1", "i-2"], Rows(Clicked(byName, "name")));
        Assert.Equal(["i-2", "i-3", "i-1"], Rows(Clicked(byName, "started")));
        Assert.Equal(["i-1", "i-3", "i-2"], Rows(Clicked(page, "started")));
        Assert.Equal(["i-1", "i-3", "i-2"], Rows(Clicked(page, "duration")));
        Assert.Equal(["i-3", "i-2", "i-1"], Rows(Clicked(page, "state")));
    }

    [Fact]
    public void TheDrillStandsAtANodeAndOpensOneInstanceWithItsHistory()
    {
        IRenderedComponent<Instances> node =
            At($"/instances?location={s_atProcessor}", Role.Observer);
        Assert.Equal(["i-2", "i-1"], Attribute(node, "tr.instance-row", "data-instance"));

        Services.GetRequiredService<NavigationManager>().NavigateTo(
            $"/instances?location={s_atProcessor}&instance=i-1");
        IRenderedComponent<Instances> one = Render<Instances>();
        Assert.Equal(
            [s_names.Name, $"node/{s_processor}", "WorkProcess/Order in parts", "Instance/i-1"],
            one.FindAll(".instance-detail h2 a.uri-step").Select(step => step.TextContent));
        Assert.StartsWith(
            "The Instance i-1: its identifier",
            one.FindAll(".instance-detail h2 a.uri-step")[^1].GetAttribute("title"),
            StringComparison.Ordinal);
        Assert.Equal(
            ["Ordered", "3", "Delivered", "1"],
            one.FindAll("dl.instance-values dt, dl.instance-values dd")
                .Select(cell => cell.TextContent.Trim()));
        Assert.Contains(
            "started", one.Find("table.instance-history tbody").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(
            ($"{s_receiver} › {s_processor}", $"received at OrdersIn on {s_receiver}"),
            (one.Find(".instance-detail dd.instance-path").TextContent,
                one.Find("table.instance-steps tbody td:nth-child(2)").TextContent));
        string[] crumbs =
        [
            "instances",
            $"cluster {s_names.Name}",
            $"node/{s_processor}",
            "WorkProcess/Order in parts",
            "Instance/i-1",
        ];
        Assert.Equal(
            crumbs, one.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
        Assert.Equal(
            one.FindAll(".instance-detail h2 a.uri-step")[^1].GetAttribute("title"),
            one.FindAll(".crumbs .crumb-btn")[^1].GetAttribute("title"));

        // Each hop of the path a link to the Definition that took it, on its
        // node: the Receive Location beneath its Port.
        string receiveLocation =
            $"{s_names.Scope}/node/{s_receiver}/ReceivePort/Orders/ReceiveLocation/OrdersIn";
        Assert.Equal(
            ($"location={Uri.EscapeDataString(receiveLocation)}", InstanceDetail.HopSaid),
            (one.Find("table.instance-steps tbody td:nth-child(2) a").GetAttribute("href")?
                    .Split('?', '&').ElementAtOrDefault(1),
                one.Find("table.instance-steps tbody td:nth-child(2) a").GetAttribute("title")));

        // A Definition's step stands the view at it: its Instances only, and
        // the crumbs down to it.
        IRenderedComponent<Instances> definition =
            Followed(one.FindAll(".instance-detail h2 a.uri-step")[2].GetAttribute("href"));
        Assert.Equal(["i-2", "i-1"], Attribute(definition, "tr.instance-row", "data-instance"));
        Assert.Equal(
            crumbs[..^1],
            definition.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void EachInstanceSaysItsPathAndTheKindOfASectionChoosesItsKind()
    {
        string sent = _place.Inside("sent.xmip");
        string sender = s_names.WithRole("sending");
        const string SendLocation = "send-location";
        File.WriteAllText(
            sent,
            $"node = \"{s_names.Scope}\"\n"
            + $"[[work_process_instances]]\nnode = \"{s_names.Scope}/node/{sender}\"\n"
            + $"kind = \"{SendLocation}\"\nwork_process = \"BillingHttps\"\nport = \"Billing\"\n"
            + Instance("j-5", "state = \"completed\"\nstarted_unix_nanos = 7000000000\n")
            + Hop("sent", sender, "BillingHttps", 7000000000, "Billing")
            + $"[[work_process_instances]]\nnode = \"{s_names.Scope}/node/{s_processor}\"\n"
            + "work_process = \"Order in parts\"\n"
            + Instance("i-1", "state = \"waiting\"\nstarted_unix_nanos = 1000000000\n"));
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(sent)));
        IRenderedComponent<Instances> page = At("/instances", Role.Observer);

        Assert.Equal(
            [
                s_names.Name,
                $"node/{sender}",
                "SendPort/Billing",
                "SendLocation/BillingHttps",
                "Instance/j-5",
            ],
            Steps(page, "j-5"));
        Assert.Equal(
            (sender, $"sent by Billing through BillingHttps on {sender}"),
            (page.Find("tr.instance-row .instance-path").TextContent,
                page.Find("tr.instance-row .instance-path").GetAttribute("title")));
        Assert.Contains(
            InstanceTable.PathSaid, Attribute(page, "table.instance-table th", "title"));
        Assert.Equal(
            [SendLocation, "work-process"],
            Attribute(page, "section.work-process", "data-kind"));
        Assert.Equal(
            ["Send Location", "Work Process"],
            page.FindAll("section.work-process .instance-kind").Select(kind => kind.TextContent));

        // The Port's step stands the view at that Port: its Location's
        // Instances only. Read last of this view, which it navigates away.
        string chosen =
            page.Find("section.work-process .instance-kind").GetAttribute("href") ?? string.Empty;
        Assert.Equal(
            ["j-5"],
            Attribute(
                Followed(page.FindAll("tr.instance-row a.uri-step")[2].GetAttribute("href")),
                "tr.instance-row",
                "data-instance"));
        Assert.Contains($"kind={SendLocation}", chosen, StringComparison.Ordinal);
        Services.GetRequiredService<NavigationManager>().NavigateTo(chosen);
        Assert.Equal(["j-5"], Attribute(Render<Instances>(), "tr.instance-row", "data-instance"));
    }

    [Fact]
    public void AnOperatorResumesOrDismissesASelectedFailedJourneyAndEachIsAudited()
    {
        IRenderedComponent<Instances> page = At("/instances", Role.Operator);

        Assert.Empty(page.FindAll(".action-bar"));
        page.Find(".message-failed input.pick").Change(true);
        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(page, "journey"));

        Bar.Take(page, "resume");
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".action-result .action-said").TextContent,
            StringComparison.Ordinal);

        page.Find(".action-bar button[data-action=dismiss]").Click();
        Assert.Contains(
            "j-1", page.Find(".action-preview .action-objects").TextContent,
            StringComparison.Ordinal);
        page.Find(".action-preview .action-confirm").Click();

        Assert.Equal(
            ["journey.resume j-1", "journey.dismiss j-1"],
            ActsAsked.Of(Audited, s_processor, "journey"));
    }

    [Fact]
    public void AFailedInstanceOpenedShowsTheActionsOfTheJourneyThatFailedIt()
    {
        IRenderedComponent<Instances> page =
            At($"/instances?location={s_atProcessor}&instance=i-2", Role.Operator);

        Assert.Contains(
            "offline: the unit cannot reach its stock",
            page.Find(".instance-threw").TextContent,
            StringComparison.Ordinal);
        Assert.Contains(
            "j-1", page.Find(".instance-detail .instance-failed-by").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(page, "journey"));

        Bar.Take(page, "resume");

        Assert.Equal(["journey.resume j-1"], ActsAsked.Of(Audited, s_processor, "journey"));
    }

    [Fact]
    public void AnObserverSeesTheJourneysActionsGrayed()
    {
        IRenderedComponent<Instances> page =
            At($"/instances?location={s_atProcessor}&instance=i-2", Role.Observer);

        Assert.All(
            page.FindAll(".instance-detail .action-bar button.action"),
            button => Assert.Equal("true", button.GetAttribute("aria-disabled")));
        Assert.Empty(ActsAsked.Of(Audited, s_processor, "journey"));
    }
}
