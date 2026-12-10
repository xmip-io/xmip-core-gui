using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Dead Message Queue view (ADR-0052, amendment 2026-10-01: *lists per
/// cluster and node, opens one to show its promoted properties and every
/// Subscription's decline, and offers Replay as an Operator act*). Rendered
/// over a publication of the test cluster whose receiving and work processing
/// nodes keep three Messages no Subscription matched: the list grouped by
/// node, the drill to a node and to one Message with its gate verdicts,
/// promoted properties and declines in the order written, Replay a Message's
/// action on the one action bar over the selected, asked of the snapshot as
/// a node's door is asked and declined by it, which is never acted on
/// (ADR-0014, amendment 2026-11-13), grayed for an Observer, and every Replay
/// in the host's audit as <c>message.replay</c>. Over the snapshot itself the
/// bar offers no Replay: it is grayed in the snapshot's words and nothing is
/// asked (ADR-0052, amendment 2026-12-09). The receiving node's Location sits
/// beneath a Receive Port, as configured (ADR-0027, amendment 2026-12-09): an
/// entry says from where it came, found by its node and its Location's name.
/// </summary>
public sealed class DeadMessagesViewTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_receiver = s_names.WithRole("receiving");
    private static readonly string s_processor = s_names.WithRole("work-processing");

    /// <summary>The Receive Location the receiving node's entries arrived
    /// at, beneath its Receive Port.</summary>
    private static readonly string s_location =
        $"{s_names.Scope}/node/{s_receiver}/ReceivePort/Orders/ReceiveLocation/orders";

    /// <summary>The receiving node's address, escaped for a query.</summary>
    private static readonly string s_atReceiver =
        Uri.EscapeDataString($"{s_names.Scope}/node/{s_receiver}");

    private readonly TestFolder _place = new("gui-dead-messages");

    // The publication every test reads.
    private readonly string _snapshot;

    public DeadMessagesViewTest()
    {
        string snapshot = _snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(
            snapshot,
            $"node = \"{s_names.Scope}\"\n"
            + Entry(s_receiver, "m-1", 1, "declines = [[\"structured\", \"no MessageType\"]]\n")
            + Entry(
                s_receiver, "m-2", 2,
                "validation = [[\"schema\", \"valid\"], [\"signature\", \"valid\"]]\n"
                + "promoted = [[\"MessageType\", \"Invoice\"], [\"Party\", \"partner-x\"]]\n"
                + "declines = [[\"structured\", \"MessageType is Invoice, not json\"], "
                + "[\"edi\", \"paused\"]]\n")
            + Entry(s_processor, "m-3", 3, string.Empty));
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(snapshot)));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
    }

    private string Audited => _place.Inside("audit");

    private static string Entry(string node, string message, int sequence, string rest)
    {
        return $"[[dead_messages]]\nnode = \"{s_names.Scope}/node/{node}\"\n"
            + $"message = \"{message}\"\nsequence = {sequence}\nlocation = \"orders\"\n"
            + $"received_unix_nanos = {sequence * 1_000_000_000L}\n{rest}";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<DeadMessages> At(string address, Role role)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return Render<DeadMessages>();
    }

    private static string[] Column(IRenderedComponent<DeadMessages> page, string column)
    {
        return
        [
            .. page.FindAll($"div.subs-row:not(.subs-head) .{column}")
                .Select(cell => cell.TextContent.Trim()),
        ];
    }

    [Fact]
    public void TheListSaysEveryMessageOfTheClusterOldestFirstAndGroupsTheNodes()
    {
        IRenderedComponent<DeadMessages> page = At("/dead-messages", Role.Observer);

        Assert.Equal(["m-1", "m-2", "m-3"], Column(page, "dead-message"));
        Assert.Equal([s_names.Name, s_names.Name, s_names.Name], Column(page, "subs-cluster"));
        Assert.Equal([s_receiver, s_receiver, s_processor], Column(page, "subs-node"));
        Assert.Equal(["orders", "orders", "orders"], Column(page, "dead-location"));
        Assert.Equal(["1", "2", "0"], Column(page, "dead-declines"));
        Assert.Equal(
            ["received ↑", "message", "cluster", "node", "Receive Location", "declines"],
            page.FindAll("a.subs-sort").Select(head => head.TextContent.Trim()));
        Assert.Equal(
            new[] { s_receiver, s_processor }.Order(StringComparer.Ordinal),
            page.FindAll("a.subs-group .label").Select(label => label.TextContent.Trim()));
        Assert.All(
            page.FindAll("a.subs-group"), group => Assert.Contains("none", group.ClassList));
        Assert.Contains(
            "3 of 3 Message(s)", page.Find(".subs-count").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEntrySaysFromWhereItsLocationTookItAndThatNoSubscriptionDid()
    {
        // The receiving node publishes its Location and draws it; the
        // work processing node publishes none, so its entry says nothing of
        // one.
        File.AppendAllText(
            _snapshot,
            $"[[records]]\nscope = \"{s_location}\"\nstate = \"fine\"\n"
            + "[topology]\nobserved_unix_nanos = 5\n"
            + $"[[topology.nodes]]\nid = \"node/{s_receiver}/receive/orders\"\n"
            + $"kind = \"endpoint\"\nscope = \"{s_location}\"\n");
        IRenderedComponent<DeadMessages> page = At("/dead-messages", Role.Observer);

        Assert.Equal(
            [
                $"from orders [{s_receiver}] → to no Subscription",
                $"from orders [{s_receiver}] → to no Subscription",
            ],
            page.FindAll(".dead-location .from-to").Select(said => said.TextContent.Trim()));
    }

    [Fact]
    public void TheDrillStandsAtANode()
    {
        IRenderedComponent<DeadMessages> node =
            At($"/dead-messages?location={s_atReceiver}", Role.Observer);

        Assert.Equal(["m-1", "m-2"], Column(node, "dead-message"));
        Assert.Empty(node.FindAll("a.subs-group"));
        Assert.Equal(
            ["dead message queue", $"cluster {s_names.Name}", $"node {s_receiver}"],
            node.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void OneMessageShowsItsVerdictsPropertiesAndDeclinesInTheOrderWritten()
    {
        IRenderedComponent<DeadMessages> page = At(
            $"/dead-messages?location={s_atReceiver}&message=m-2", Role.Observer);

        Assert.Contains(
            $"Message m-2 on {s_receiver}", page.Find(".dead-detail h2").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(
            ["schema", "valid", "signature", "valid"], Pairs(page, "validation"));
        Assert.Equal(
            ["MessageType", "Invoice", "Party", "partner-x"], Pairs(page, "promoted"));
        Assert.Equal(
            ["structured", "MessageType is Invoice, not json", "edi", "paused"],
            Pairs(page, "declines"));
        Assert.Equal(
            ["dead message queue", $"cluster {s_names.Name}", $"node {s_receiver}", "message m-2"],
            page.FindAll(".crumbs .crumb-btn").Select(crumb => crumb.TextContent.Trim()));
    }

    [Fact]
    public void AnObserverIsShownReplayGrayed()
    {
        IRenderedComponent<DeadMessages> list = At("/dead-messages", Role.Observer);
        Assert.Empty(list.FindAll(".action-bar"));

        list.Find(".subs-head input.pick").Change(true);
        IElement replay = list.Find(".action-bar button[data-action=replay]");
        Assert.Equal("true", replay.GetAttribute("aria-disabled"));
        Assert.StartsWith("REFUSED:", replay.GetAttribute("title"), StringComparison.Ordinal);

        Services.GetRequiredService<NavigationManager>().NavigateTo(
            $"/dead-messages?location={s_atReceiver}&message=m-2");
        IRenderedComponent<DeadMessages> one = Render<DeadMessages>();
        Assert.Single(one.FindAll(".dead-detail"));
        Assert.Equal(
            "true",
            one.Find(".dead-detail button[data-action=replay]").GetAttribute("aria-disabled"));
        Assert.Empty(ActsAsked.Of(Audited, s_receiver, "message"));
    }

    [Fact]
    public void AnOperatorReplaysTheSelectedAndEveryReplayIsAudited()
    {
        IRenderedComponent<DeadMessages> page = At("/dead-messages", Role.Operator);

        // The head selects every row shown, and again lets every one go.
        page.Find(".subs-head input.pick").Change(true);
        Assert.Contains("· 3", page.Find(".action-type").TextContent, StringComparison.Ordinal);
        page.Find(".subs-head input.pick").Change(false);
        Assert.Empty(page.FindAll(".action-bar"));

        page.FindAll("div.subs-row:not(.subs-head) input.pick")[1].Change(true);
        Assert.Equal(["Replay"], Bar.Actions(page, "message"));
        IElement replay = page.Find("button[data-action=replay]");
        Assert.Equal("false", replay.GetAttribute("aria-disabled"));
        Assert.Equal(Replay.Says, replay.GetAttribute("title"));

        Bar.Take(page, "replay");

        Assert.Equal(["message.replay m-2"], ActsAsked.Of(Audited, s_receiver, "message"));
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".action-result .action-said").TextContent,
            StringComparison.Ordinal);

        string audit = File.ReadAllText(Path.Combine(Audited, "audit.toml"));
        Assert.Contains("action = \"message.replay\"", audit, StringComparison.Ordinal);
        Assert.Contains("\"message\" = \"m-2\"", audit, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOpenedMessageIsReplayedAndSaysWhatAReplayDoes()
    {
        IRenderedComponent<DeadMessages> page = At(
            $"/dead-messages?location={s_atReceiver}&message=m-1", Role.Operator);

        Assert.Equal(
            Replay.Says,
            page.Find(".dead-detail button[data-action=replay]").GetAttribute("title"));

        Bar.Take(page, "replay");

        Assert.Equal(["message.replay m-1"], ActsAsked.Of(Audited, s_receiver, "message"));
    }

    [Fact]
    public void OverTheSnapshotItselfReplayIsGrayedInItsWordsAndNothingIsAsked()
    {
        // The demo of 2026-12-09 found the views over a roll's snapshot
        // drawing Replay as if it would be taken, every press refused. The
        // bar reads what the surface says it takes, never its kind.
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(_snapshot)));
        IRenderedComponent<DeadMessages> page = At("/dead-messages", Role.Operator);

        page.Find(".subs-head input.pick").Change(true);
        IElement replay = page.Find(".action-bar button[data-action=replay]");
        Assert.Equal("true", replay.GetAttribute("aria-disabled"));
        Assert.Contains("grayed", replay.ClassList);
        Assert.Equal(SnapshotOperator.NotActed, replay.GetAttribute("title"));
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".subs-count").TextContent,
            StringComparison.Ordinal);

        replay.Click();
        Assert.Empty(page.FindAll(".action-preview"));
        Assert.Empty(ActsAsked.Of(Audited, s_receiver, "message"));
    }

    // Replay, as the runtime declares it on a Message.
    private static ActionDeclared Replay =>
        RuntimeLibrary.Rules.Actions.Named(ObjectTypeNumber.Message, "replay")
        ?? throw new InvalidOperationException("the runtime declares no Replay");

    [Fact]
    public void AColumnOrdersTheOtherWayWhenAsked()
    {
        IRenderedComponent<DeadMessages> sorted =
            At("/dead-messages?sort=declines&order=descending", Role.Observer);

        Assert.Equal(["m-2", "m-1", "m-3"], Column(sorted, "dead-message"));
    }

    private static string[] Pairs(IRenderedComponent<DeadMessages> page, string kind)
    {
        return
        [
            .. page.FindAll($"dl.dead-{kind} dt, dl.dead-{kind} dd")
                .Select(cell => cell.TextContent.Trim()),
        ];
    }
}
