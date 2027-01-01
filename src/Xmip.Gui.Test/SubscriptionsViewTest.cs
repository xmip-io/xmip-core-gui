using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Subscriptions view (the owner, 2026-09-30: *a Subscription view, for
/// all subscriptions per cluster, with pause and resume, but not remove. That
/// is handled with the TOML configuration files*; ADR-0013, amendment of the
/// same date). Rendered over a publication of the test cluster whose receiving
/// and sending nodes route by three Subscriptions: the list,
/// the drill to a node and to one Subscription with its configuration as the
/// file says it, the actions of the selected on the one action bar — Pause
/// and Resume, never Remove, one grayed where it does not apply with why —
/// declined by the snapshot, which is never acted on (ADR-0014, amendment
/// 2026-11-13), every action grayed for an Observer, and every action in the
/// host's audit as <c>subscription.&lt;action&gt;</c>.
/// </summary>
public sealed class SubscriptionsViewTest : BunitContext
{
    private const string Edi = "[[subscriptions]]\nname = \"edi\"\n"
        + "filter = 'message.MessageType == \"edi\"'\nsend_port = \"RoundTripOut\"";

    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_sender = s_names.WithRole("sending");

    /// <summary>The receiving node's address, escaped for a query.</summary>
    private static readonly string s_atReceiver =
        Uri.EscapeDataString($"{s_names.Scope}/node/{s_receiver}");

    private readonly TestFolder _place = new("gui-subscriptions");

    public SubscriptionsViewTest()
    {
        string snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(
            snapshot,
            $"node = \"{s_names.Scope}\"\n"
            + Entry(s_receiver, "structured", "active", 12, 0)
            + Entry(s_receiver, "edi", "paused", 3, 9)
            + Entry(s_sender, "flat", "active", 40, 0));
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(snapshot)));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
    }

    private string Audited => _place.Inside("audit");

    private static string Entry(string node, string name, string state, int picked, int held)
    {
        string configuration = name == "edi"
            ? Edi
            : $"[[subscriptions]]\nname = \"{name}\"";

        return $"[[subscriptions]]\nnode = \"{s_names.Scope}/node/{node}\"\nname = \"{name}\"\n"
            + "application = \"RoundTrip\"\n"
            + $"filter = 'message.MessageType == \"{name}\"'\n"
            + "destination = \"the Send Port 'RoundTripOut'\"\n"
            + "file = \"applications/round-trip.xmip\"\n"
            + $"configuration = '''\n{configuration}'''\n"
            + (state == "paused" ? "by = \"alice\"\n" : string.Empty)
            + $"state = \"{state}\"\npicked_up = {picked}\nheld = {held}\n";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<Subscriptions> At(string address, Role role)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<Subscriptions>();
    }

    private static string[] Column(IRenderedComponent<Subscriptions> page, string column)
    {
        return
        [
            .. page.FindAll($"div.subs-row:not(.subs-head) .subs-{column}")
                .Select(cell => cell.TextContent.Trim()),
        ];
    }

    [Fact]
    public void TheListSaysEverySubscriptionOfTheClusterAndGroupsTheNodes()
    {
        IRenderedComponent<Subscriptions> page = At("/subscriptions", Role.Observer);

        // By its configured name, the first column, then by node.
        Assert.Equal(["edi", "flat", "structured"], Column(page, "name"));
        Assert.Equal([s_names.Name, s_names.Name, s_names.Name], Column(page, "cluster"));
        Assert.Equal([s_receiver, s_sender, s_receiver], Column(page, "node"));
        Assert.Equal(
            [
                "message.MessageType == \"edi\"",
                "message.MessageType == \"flat\"",
                "message.MessageType == \"structured\"",
            ],
            Column(page, "filter"));
        Assert.All(
            Column(page, "destination"),
            leads => Assert.Equal("the Send Port 'RoundTripOut'", leads));
        Assert.Equal(["paused", "active", "active"], Column(page, "state"));
        Assert.Equal(
            ["subscription ↑", "cluster", "node", "filter", "leads to", "state", "picked up",
                "held", "since"],
            page.FindAll("a.subs-sort").Select(head => head.TextContent.Trim()));
        Assert.Equal(
            [s_receiver, s_sender],
            page.FindAll("a.subs-group .label").Select(label => label.TextContent.Trim()));
        Assert.Contains("1 paused", page.Find(".subs-count").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDrillStandsAtANode()
    {
        IRenderedComponent<Subscriptions> node =
            At($"/subscriptions?location={s_atReceiver}", Role.Observer);

        Assert.Equal(["edi", "structured"], Column(node, "name"));
        Assert.Empty(node.FindAll("a.subs-group"));
        Assert.Equal(
            ["subscriptions", $"cluster {s_names.Name}", $"node {s_receiver}"],
            node.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void OneSubscriptionShowsItsConfigurationAsTheFileSaysIt()
    {
        IRenderedComponent<Subscriptions> page = At(
            $"/subscriptions?location={s_atReceiver}&name=edi", Role.Observer);

        Assert.Contains(
            $"Subscription edi on {s_receiver}", page.Find(".subs-detail h2").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(Edi, page.Find("pre.subs-configuration").TextContent.TrimEnd('\n'));
        Assert.Equal("applications/round-trip.xmip", page.Find(".subs-file").TextContent);
        Assert.Equal("alice", page.Find(".subs-by").TextContent);
        Assert.Contains(
            "RoundTrip", page.Find(".subs-fields").TextContent, StringComparison.Ordinal);
        Assert.Equal(
            ["subscriptions", $"cluster {s_names.Name}", $"node {s_receiver}", "subscription edi"],
            page.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void AnObserverIsShownEveryActionGrayedWithTheRefusal()
    {
        IRenderedComponent<Subscriptions> list = At("/subscriptions", Role.Observer);
        Assert.Empty(list.FindAll(".action-bar"));

        list.Find(".subs-head input.pick").Change(true);

        Assert.Equal(["Pause", "Resume", "Debug"], Bar.Actions(list, "subscription"));
        Assert.All(list.FindAll(".action-bar button.action"), button =>
        {
            Assert.Equal("true", button.GetAttribute("aria-disabled"));
            Assert.StartsWith("REFUSED:", button.GetAttribute("title"), StringComparison.Ordinal);
            Assert.Contains("only an Operator acts", button.GetAttribute("title"),
                StringComparison.Ordinal);
        });

        // A grayed action asks nothing: no preview, no act.
        list.Find(".action-bar button[data-action=pause]").Click();
        Assert.Empty(list.FindAll(".action-preview"));

        Services.GetRequiredService<NavigationManager>().NavigateTo(
            $"/subscriptions?location={s_atReceiver}&name=edi");
        IRenderedComponent<Subscriptions> one = Render<Subscriptions>();
        Assert.Single(one.FindAll(".subs-detail"));
        Assert.All(
            one.FindAll(".subs-detail .action-bar button.action"),
            button => Assert.Equal("true", button.GetAttribute("aria-disabled")));
        Assert.Empty(ActsAsked.Of(Audited, s_receiver, "subscription"));
    }

    [Fact]
    public void AnOperatorPausesAndResumesTheSelectedAndIsOfferedNoRemove()
    {
        IRenderedComponent<Subscriptions> page = At("/subscriptions", Role.Operator);

        // Nothing is selected: no bar. Every row its checkbox, the head one
        // for every row shown.
        Assert.Empty(page.FindAll(".action-bar"));
        Assert.Equal(4, page.FindAll("input.pick").Count);

        page.FindAll("div.subs-row:not(.subs-head) input.pick")[2].Change(true);

        // structured, active: Pause applies, Resume is grayed with why.
        Assert.Equal(["Pause", "Resume", "Debug"], Bar.Actions(page, "subscription"));
        Assert.Equal(
            "false", page.Find("button[data-action=pause]").GetAttribute("aria-disabled"));
        Assert.Equal(
            "true", page.Find("button[data-action=resume]").GetAttribute("aria-disabled"));
        Assert.Contains("not paused", page.Find("button[data-action=resume]").GetAttribute("title"),
            StringComparison.Ordinal);
        // Nothing offers to remove one; the view says where that is done.
        Assert.DoesNotContain("remove", page.Markup.Replace(
            SubscriptionRecord.Configured, string.Empty, StringComparison.Ordinal),
            StringComparison.OrdinalIgnoreCase);
        Assert.Equal(
            SubscriptionRecord.Configured, page.Find(".subs-configured").TextContent);

        Bar.Take(page, "pause");

        page.FindAll("div.subs-row:not(.subs-head) input.pick")[2].Change(false);
        page.FindAll("div.subs-row:not(.subs-head) input.pick")[0].Change(true);
        Bar.Take(page, "resume");

        Assert.Equal(
            ["subscription.pause structured", "subscription.resume edi"],
            ActsAsked.Of(Audited, s_receiver, "subscription"));
        // A snapshot is never acted on: said per object, in its words.
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".action-result .action-said").TextContent,
            StringComparison.Ordinal);

        string audit = File.ReadAllText(Path.Combine(Audited, "audit.toml"));
        Assert.Contains("action = \"subscription.pause\"", audit, StringComparison.Ordinal);
        Assert.Contains("action = \"subscription.resume\"", audit, StringComparison.Ordinal);
        Assert.Contains("\"subscription\" = \"structured\"", audit, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOpenedSubscriptionShowsItsActionsAndPauseGrayedWhilePaused()
    {
        IRenderedComponent<Subscriptions> page = At(
            $"/subscriptions?location={s_atReceiver}&name=edi", Role.Operator);

        IElement pause = page.Find(".subs-detail button[data-action=pause]");
        Assert.Equal("true", pause.GetAttribute("aria-disabled"));
        Assert.Contains("already paused", pause.GetAttribute("title"), StringComparison.Ordinal);
        Assert.Equal(
            "false",
            page.Find(".subs-detail button[data-action=resume]").GetAttribute("aria-disabled"));

        Bar.Take(page, "resume");

        Assert.Equal(
            ["subscription.resume edi"], ActsAsked.Of(Audited, s_receiver, "subscription"));
    }

    [Fact]
    public void AColumnOrdersTheOtherWayWhenAsked()
    {
        IRenderedComponent<Subscriptions> sorted =
            At("/subscriptions?sort=picked-up&order=descending", Role.Observer);

        Assert.Equal(
            ["40", "12", "3"],
            Column(sorted, "figure").Where((_, index) => index % 2 == 0));
    }
}
