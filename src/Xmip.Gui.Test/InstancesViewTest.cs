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
/// runs Order in parts — one Instance waiting for the rest of its order, one
/// failed by a Message that waits in its queue — and whose receiving node
/// runs Returns. Each Work Process with its Instances and the Messages that
/// failed in its queue; the drill to a node and to one Instance with its
/// values and history of Messages; a failed Journey's Resume and Dismiss on
/// the one action bar, declined by the snapshot, which is never acted on
/// (ADR-0014, amendment 2026-11-13), each in the host's audit as
/// <c>journey.resume</c> or <c>journey.dismiss</c>; grayed for an Observer.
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
            + "turns = 2\nupdated_unix_nanos = 5000000000\n";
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

    [Fact]
    public void EachWorkProcessListsItsInstancesAndTheMessagesThatFailedInItsQueue()
    {
        IRenderedComponent<Instances> page = At("/instances", Role.Observer);

        Assert.Equal(
            ["Order in parts", "Returns"],
            Attribute(page, "section.work-process", "data-work-process"));
        Assert.Equal(["i-2", "i-3", "i-1"], Attribute(page, "tr.instance-row", "data-instance"));
        // Headed by its kind, its Work Process and its identifier, the tooltip
        // saying each (ADR-0066, amendment 2026-12-08).
        Assert.Equal(
            [
                "Work Process Order in parts · i-2",
                "Work Process Returns · i-3",
                "Work Process Order in parts · i-1",
            ],
            page.FindAll("tr.instance-row .instance-heading a")
                .Select(link => link.TextContent.Trim()));
        Assert.All(
            Attribute(page, "tr.instance-row .instance-heading a", "title"),
            title => Assert.Equal(3, title.Split(" · ").Length));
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
            string link = shown.Find($"th[data-column='{column}'] a").GetAttribute("href") ?? "";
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
            "Work Process Order in parts · i-1", one.Find(".instance-detail h2").TextContent);
        Assert.StartsWith(
            "Work Process: ", one.Find(".instance-detail h2").GetAttribute("title"),
            StringComparison.Ordinal);
        Assert.Equal(
            ["Ordered", "3", "Delivered", "1"],
            one.FindAll("dl.instance-values dt, dl.instance-values dd")
                .Select(cell => cell.TextContent.Trim()));
        Assert.Contains(
            "started", one.Find("table.instance-history tbody").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(
            [
                "instances",
                $"cluster {s_names.Name}",
                $"node {s_processor}",
                "Work Process Order in parts · i-1",
            ],
            one.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
        Assert.Equal(
            one.Find(".instance-detail h2").GetAttribute("title"),
            one.FindAll(".crumbs .crumb-btn")[^1].GetAttribute("title"));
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
