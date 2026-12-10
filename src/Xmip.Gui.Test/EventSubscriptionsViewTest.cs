using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Event subscriptions view (the owner, 2026-09-29: *operation needs a view of
/// event subscriptions. Subscriber, Cluster, Node, Action. One should be able
/// to pause, resume and remove event subscriptions*; ADR-0065, amendment of
/// the same date). Rendered over a publication of the test cluster whose
/// receiving and sending nodes hold three Event subscriptions: the list, the
/// drill, the order, the actions of the selected on the one action bar —
/// Pause, Resume and Remove, declined by the snapshot, which is never acted
/// on (ADR-0014, amendment 2026-11-13) — every action grayed for an
/// Observer, and every action in the host's audit by its type's word and
/// its own (ADR-0052, amendment 2026-12-09).
/// </summary>
public sealed class EventSubscriptionsViewTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_nodes = $"{s_names.Scope}/node";

    /// <summary>The receiving node's address, escaped for a query.</summary>
    private static readonly string s_atReceiver = Uri.EscapeDataString($"{s_nodes}/{s_receiver}");

    private readonly TestFolder _place = new("gui-event-subscriptions");

    public EventSubscriptionsViewTest()
    {
        string snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(
            snapshot,
            $"node = \"{s_names.Scope}\"\n"
            + Entry(s_receiver, 1, "every Event", "active", 3)
            + Entry(s_receiver, 2, "every Event ending failure", "paused", 9)
            + Entry(s_sender, 1, "every Event", "active", 0)
            + $"[[unheard]]\nby = \"{s_nodes}/{s_receiver}\"\nnode = \"{s_nodes}/{s_processor}\"\n"
            + "since_unix_nanos = 1790000000000000000\nwhy = \"connection refused\"\n");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(snapshot)));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
    }

    private string Audited => _place.Inside("audit");

    private static string Entry(string node, int id, string action, string state, int queued)
    {
        return $"[[event_subscriptions]]\nnode = \"{s_nodes}/{node}\"\nid = {id}\n"
            + $"subscriber = \"{(id == 1 ? "operations" : "on-call")}\"\n"
            + $"party = \"0199a0a0-0000-7000-8000-00000000000{id}\"\n"
            + $"action = \"{action}\"\nscope = \"{s_nodes}/{node}\"\n"
            + $"state = \"{state}\"\nqueued = {queued}\ncapacity = 64\n";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<EventSubscriptions> At(string address, Role role)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<EventSubscriptions>();
    }

    private static string[] Column(IRenderedComponent<EventSubscriptions> page, string column)
    {
        return
        [
            .. page.FindAll($"div.subs-row:not(.subs-head) .{column}")
                .Select(cell => cell.TextContent.Trim()),
        ];
    }

    [Fact]
    public void AMemberANodeDoesNotHearIsSaidInOneLineAndOfferedNoAct()
    {
        IRenderedComponent<EventSubscriptions> page = At("/event-subscriptions", Role.Operator);

        string said = Assert.Single(page.FindAll("ul.unheard li")).TextContent.Trim();
        Assert.Equal(
            $"{s_receiver}: not hearing {s_nodes}/{s_processor} since 2026-09-21T14:13:20Z: "
            + "connection refused",
            said);
        Assert.Empty(page.FindAll("ul.unheard button"));
    }

    [Fact]
    public void ANodeThatHearsEveryMemberSaysNothingUnheard()
    {
        IRenderedComponent<EventSubscriptions> page =
            At($"/event-subscriptions?location={s_nodes}/{s_sender}", Role.Operator);

        Assert.Empty(page.FindAll("ul.unheard li"));
    }

    [Fact]
    public void TheListSaysSubscriberClusterNodeAndActionAndGroupsTheNodes()
    {
        IRenderedComponent<EventSubscriptions> page = At("/event-subscriptions", Role.Observer);

        Assert.Equal([s_names.Name, s_names.Name, s_names.Name], Column(page, "subs-cluster"));
        // By subscriber, the first column — the name its Party was declared
        // with, never its identifier — and then by node and number.
        Assert.Equal(["on-call", "operations", "operations"], Column(page, "event-subscriber"));
        Assert.Equal([s_receiver, s_receiver, s_sender], Column(page, "subs-node"));
        Assert.Equal(
            ["every Event ending failure", "every Event", "every Event"],
            Column(page, "event-action"));
        Assert.Equal(["paused", "active", "active"], Column(page, "subs-state"));
        Assert.Equal(
            [s_receiver, s_sender],
            page.FindAll("a.subs-group .label").Select(label => label.TextContent.Trim()));
        Assert.Contains("1 paused", page.Find(".subs-count").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AnObserverIsShownEveryActionGrayed()
    {
        IRenderedComponent<EventSubscriptions> page =
            At($"/event-subscriptions?location={s_atReceiver}&id=2", Role.Observer);

        Assert.Contains(
            $"Event subscription 2 on {s_receiver}", page.Find(".subs-detail h2").TextContent,
            StringComparison.Ordinal);
        string detail = page.Find(".subs-fields").TextContent;
        Assert.Contains("on-call", detail, StringComparison.Ordinal);
        Assert.Contains(
            "0199a0a0-0000-7000-8000-000000000002", detail, StringComparison.Ordinal);
        Assert.Equal(["Pause", "Resume", "Remove"], Bar.Actions(page, Type.Word));
        Assert.All(page.FindAll(".action-bar button.action"), button =>
        {
            Assert.Equal("true", button.GetAttribute("aria-disabled"));
            Assert.StartsWith("REFUSED:", button.GetAttribute("title"), StringComparison.Ordinal);
        });
        Assert.Empty(ActsAsked.Of(Audited, s_receiver, Type.Word));
    }

    [Fact]
    public void AnOperatorPausesResumesAndRemovesTheSelectedAndEveryOneIsAudited()
    {
        IRenderedComponent<EventSubscriptions> page = At("/event-subscriptions", Role.Operator);

        // Rows: on-call 2 (paused) and operations 1 on the receiving node,
        // operations 1 on the sending node.
        Pick(page, 1, true);
        Assert.Equal(["Pause", "Resume", "Remove"], Bar.Actions(page, Type.Word));
        Assert.Contains(
            "not paused", page.Find("button[data-action=resume]").GetAttribute("title"),
            StringComparison.Ordinal);
        Bar.Take(page, "pause");

        Pick(page, 1, false);
        Pick(page, 0, true);
        Bar.Take(page, "resume");

        Pick(page, 0, false);
        Pick(page, 2, true);
        Assert.Equal(
            "false", page.Find("button[data-action=remove]").GetAttribute("aria-disabled"));
        Bar.Take(page, "remove");

        Assert.Equal(
            [$"{Type.Audited}.pause 1", $"{Type.Audited}.resume 2"],
            ActsAsked.Of(Audited, s_receiver, Type.Word));
        Assert.Equal([$"{Type.Audited}.remove 1"], ActsAsked.Of(Audited, s_sender, Type.Word));
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".action-result .action-said").TextContent,
            StringComparison.Ordinal);

        string audit = File.ReadAllText(Path.Combine(Audited, "audit.toml"));
        foreach (string act in new[] { "pause", "resume", "remove" })
        {
            Assert.Contains(
                $"action = \"{Type.Audited}.{act}\"", audit, StringComparison.Ordinal);
        }
    }

    // The Event subscription type, as the runtime declares it.
    private static ObjectType Type => RuntimeLibrary.Rules.Actions.Of(
        ObjectTypeNumber.EventSubscription)
        ?? throw new InvalidOperationException("the runtime declares no Event subscription");

    // Select the row at `row`, or let it go.
    private static void Pick(IRenderedComponent<EventSubscriptions> page, int row, bool on)
    {
        page.FindAll("div.subs-row:not(.subs-head) input.pick")[row].Change(on);
    }

    [Fact]
    public void TheDrillStandsAtANode()
    {
        IRenderedComponent<EventSubscriptions> node =
            At($"/event-subscriptions?location={s_atReceiver}", Role.Observer);

        Assert.Equal([s_receiver, s_receiver], Column(node, "subs-node"));
        Assert.Empty(node.FindAll("a.subs-group"));
        Assert.Equal(
            ["event subscriptions", $"cluster {s_names.Name}", $"node {s_receiver}"],
            node.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void AColumnOrdersTheOtherWayWhenAsked()
    {
        IRenderedComponent<EventSubscriptions> sorted =
            At("/event-subscriptions?sort=queued&order=descending", Role.Observer);
        Assert.Equal(["9 of 64", "3 of 64", "0 of 64"], Column(sorted, "subs-figure").Where(
            (_, index) => index % 3 == 0));
    }
}
