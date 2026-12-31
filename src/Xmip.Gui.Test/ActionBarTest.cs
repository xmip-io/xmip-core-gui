using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The one action bar every view shares (ADR-0052, amendment 2026-12-09; the
/// owner: <i>An Action can be done to an item that can be handled, regardless
/// how it is found</i>): the selected grouped by type, mixed types a group
/// each under its type's name, every action each type declares shown, one
/// that does not apply grayed with the runtime's reason as its tooltip — a
/// Replay on a Message that has a Journey, a Pause on a Subscription already
/// paused, a Send Port's Resume while it is not paused — and an Observer seeing
/// every one grayed; an action chosen shows its preview, each object with
/// whether it applies, is taken only once confirmed, on those it applies to,
/// and says what came of each object. Rendered over a surface the test
/// composes (<see cref="ScriptedSurface"/>), which takes every act and
/// records it; the previews are the runtime's.
/// </summary>
public sealed class ActionBarTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_sending =
        $"{s_names.Scope}/node/{s_names.WithRole("sending")}";
    private static readonly string s_receiving =
        $"{s_names.Scope}/node/{s_names.WithRole("receiving")}";

    private readonly TestFolder _place = new("gui-action-bar");

    private readonly ScriptedSurface _surface = new();

    public ActionBarTest()
    {
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", _place.Path));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<ActionBar> On(Role role, params IActionable[] objects)
    {
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));

        return Render<ActionBar>(parameters => parameters
            .Add(bar => bar.Surface, _surface)
            .Add(bar => bar.Objects, objects));
    }

    // The button of the action `word` in the group of the type `type`, on
    // the bar `view` renders.
    private static IElement Button<TComponent>(
        IRenderedComponent<TComponent> view, string type, string word)
        where TComponent : IComponent
    {
        return view.Find($".action-group[data-type={type}] button[data-action={word}]");
    }

    // What the runtime's preview says of `action` on `one`, which a grayed
    // button carries as its tooltip.
    private static string Said(ushort type, string action, IActionable one)
    {
        ActionDeclared declared = RuntimeLibrary.Rules.Actions.Named(type, action)
            ?? throw new InvalidOperationException($"the runtime declares no {action}");

        return Assert.Single(RuntimeLibrary.Rules.Actions.Preview(declared.Id, [one]).Objects).Said;
    }

    [Fact]
    public void NothingSelectedShowsNoBar()
    {
        IRenderedComponent<ActionBar> bar = On(Role.Operator);

        Assert.Empty(bar.FindAll(".action-bar"));
    }

    [Fact]
    public void ReplayIsGrayedOnAMessageThatHasAJourneyWithWhy()
    {
        ScopeObject journeyed = new(ObjectTypeNumber.Message, s_receiving, "m-1", "has Journeys");
        IRenderedComponent<ActionBar> bar = On(Role.Operator, journeyed);

        IElement replay = Button(bar, "message", "replay");
        Assert.Equal("true", replay.GetAttribute("aria-disabled"));
        Assert.Contains("grayed", replay.ClassList);
        Assert.Equal(
            Said(ObjectTypeNumber.Message, "replay", journeyed), replay.GetAttribute("title"));
        Assert.NotEmpty(replay.GetAttribute("title")!);

        // Grayed, it asks nothing.
        replay.Click();
        Assert.Empty(bar.FindAll(".action-preview"));
        Assert.Empty(_surface.Acts);
    }

    [Fact]
    public void AFailedJourneyOffersResumeAndDismiss()
    {
        IRenderedComponent<ActionBar> bar = On(
            Role.Operator, new XmipFailedMessageRecord(s_sending, "invoices", "j-1", 3, "refused"));

        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(bar, "journey"));
        Assert.All(
            bar.FindAll("button.action"),
            button => Assert.Equal("false", button.GetAttribute("aria-disabled")));
        Assert.Equal(
            RuntimeLibrary.Rules.Actions.Named(ObjectTypeNumber.Journey, "dismiss")!.Says,
            Button(bar, "journey", "dismiss").GetAttribute("title"));
        Assert.DoesNotContain(bar.FindAll("button.action"), button =>
            button.TextContent.Contains("Retry", StringComparison.Ordinal));
    }

    [Fact]
    public void PauseIsGrayedOnASubscriptionAlreadyPausedWithItsReason()
    {
        ScopeObject paused = new(ObjectTypeNumber.Subscription, s_receiving, "edi", "paused");
        IRenderedComponent<ActionBar> bar = On(Role.Operator, paused);

        IElement pause = Button(bar, "subscription", "pause");
        Assert.Equal("true", pause.GetAttribute("aria-disabled"));
        Assert.Equal(
            Said(ObjectTypeNumber.Subscription, "pause", paused), pause.GetAttribute("title"));
        Assert.Equal(
            "false", Button(bar, "subscription", "resume").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void AnEventSubscriptionIsRemovedOnceConfirmed()
    {
        IRenderedComponent<ActionBar> bar = On(
            Role.Operator,
            new ScopeObject(ObjectTypeNumber.EventSubscription, s_receiving, "1", "active"));

        Assert.Equal(["Pause", "Resume", "Remove"], Bar.Actions(bar, "event-subscription"));
        Button(bar, "event-subscription", "remove").Click();
        Assert.Empty(_surface.Acts);
        bar.Find(".action-preview .action-confirm").Click();

        Assert.Equal(["remove 1"], _surface.Acts);
    }

    [Fact]
    public void AFineSendPortOffersPauseAndGraysResumeAsNotPaused()
    {
        ScopeObject port = new(
            ObjectTypeNumber.SendPort, s_sending, $"{s_sending}/SendPort/invoices", "fine");
        IRenderedComponent<ActionBar> bar = On(Role.Operator, port);

        Assert.Equal(["Pause", "Resume"], Bar.Actions(bar, "send-port"));
        Assert.Equal(
            ActionKind.Act,
            RuntimeLibrary.Rules.Actions.Named(ObjectTypeNumber.SendPort, "pause")!.Kind);
        IElement pause = Button(bar, "send-port", "pause");
        Assert.Equal("false", pause.GetAttribute("aria-disabled"));
        IElement resume = Button(bar, "send-port", "resume");
        Assert.Equal("true", resume.GetAttribute("aria-disabled"));
        Assert.Equal("not paused", Said(ObjectTypeNumber.SendPort, "resume", port));
        Assert.Equal(
            Said(ObjectTypeNumber.SendPort, "resume", port), resume.GetAttribute("title"));
    }

    [Fact]
    public void ASendPortOrReceiveLocationTheTopologyDrawsIsAnObjectOfTheBar()
    {
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        string send = $"{s_sending}/SendPort";
        string receive = $"{s_sending}/ReceiveLocation";
        TopologyNode stage = Drawn("n/send", "n", "Send", TopologyNodeKind.Stage, send);
        TopologyNode port = Drawn(
            "n/send/invoices", "n/send", "invoices", TopologyNodeKind.Endpoint, $"{send}/invoices");
        TopologySnapshot drawn = new(
            [
                Drawn("n", null, "sending", TopologyNodeKind.Node, s_sending),
                stage,
                port,
                Drawn("n/receive", "n", "Receive", TopologyNodeKind.Stage, receive),
                Drawn(
                    "n/receive/orders", "n/receive", "orders", TopologyNodeKind.Endpoint,
                    $"{receive}/orders"),
            ],
            [],
            DateTimeOffset.UnixEpoch,
            "drawn by the test");

        // A stage opened: its Send Port listed with a checkbox, selected into
        // the bar as a Send Port, found fine: its Pause offered, its Resume
        // grayed as not paused.
        IRenderedComponent<TopologyInspector> inspector = Render<TopologyInspector>(
            parameters => parameters
                .Add(shown => shown.Snapshot, drawn)
                .Add(shown => shown.FocusNode, stage)
                .Add(shown => shown.Surface, _surface));
        Assert.Empty(inspector.FindAll(".action-bar"));
        inspector.Find(".topology-beneath input.pick").Change(true);

        Assert.Equal(["Pause", "Resume"], Bar.Actions(inspector, "send-port"));
        IElement pause = Button(inspector, "send-port", "pause");
        Assert.Equal("false", pause.GetAttribute("aria-disabled"));
        Assert.Equal(
            RuntimeLibrary.Rules.Actions.Named(ObjectTypeNumber.SendPort, "pause")!.Says,
            pause.GetAttribute("title"));
        IElement resume = Button(inspector, "send-port", "resume");
        Assert.Equal("true", resume.GetAttribute("aria-disabled"));
        Assert.Equal("not paused", resume.GetAttribute("title"));

        // The Port opened: the bar shows it, a Receive Location the same.
        inspector.Render(parameters => parameters.Add(shown => shown.FocusNode, port));
        Assert.Contains(
            "send-port",
            inspector.FindAll(".action-group").Select(group => group.GetAttribute("data-type")));
        inspector.Render(parameters => parameters.Add(
            shown => shown.FocusNode, drawn.Nodes.Single(node => node.Label == "orders")));
        Assert.Contains(
            "receive-location",
            inspector.FindAll(".action-group").Select(group => group.GetAttribute("data-type")));
        Assert.Empty(_surface.Acts);
    }

    [Fact]
    public void AMixedSelectionIsGroupedByTypeEachUnderItsName()
    {
        IRenderedComponent<ActionBar> bar = On(
            Role.Operator,
            new ScopeObject(ObjectTypeNumber.Message, s_receiving, "m-1", ObjectState.NoJourney),
            new XmipFailedMessageRecord(s_sending, "invoices", "j-1", 3, "refused"),
            new ScopeObject(ObjectTypeNumber.Subscription, s_receiving, "edi", "active"),
            new ScopeObject(ObjectTypeNumber.Message, s_receiving, "m-2", ObjectState.NoJourney));

        Assert.Equal(
            ["message", "journey", "subscription"],
            bar.FindAll(".action-group").Select(group => group.GetAttribute("data-type")));
        Assert.Equal(
            ["Message · 2", "Journey · 1", "Subscription · 1"],
            bar.FindAll(".action-type").Select(type => type.TextContent.Trim()));
        Assert.All(
            bar.FindAll(".action-type"),
            type => Assert.False(string.IsNullOrEmpty(type.GetAttribute("title"))));
        Assert.Equal(["Replay"], Bar.Actions(bar, "message"));
        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(bar, "journey"));
        Assert.Equal(["Pause", "Resume", "Debug"], Bar.Actions(bar, "subscription"));
    }

    [Fact]
    public void APreviewListsEveryObjectThenAConfirmationTakesThoseItAppliesToAndSaysEach()
    {
        ScopeObject dismissed = new(ObjectTypeNumber.Journey, s_sending, "j-2", "Dismissed");
        IRenderedComponent<ActionBar> bar = On(
            Role.Operator,
            new XmipFailedMessageRecord(s_sending, "invoices", "j-1", 3, "refused"),
            dismissed);

        IElement resume = Button(bar, "journey", "resume");
        Assert.Equal("false", resume.GetAttribute("aria-disabled"));
        Assert.Contains(
            "Applies to 1 of 2", resume.GetAttribute("title"), StringComparison.Ordinal);

        resume.Click();

        // The preview: what it asks, and every object — the one it does not
        // apply to grayed with why. Nothing asked yet.
        IElement preview = bar.Find(".action-preview");
        Assert.False(string.IsNullOrEmpty(preview.QuerySelector(".action-asks")!.TextContent));
        Assert.Equal(
            ["applies", "grayed"],
            bar.FindAll(".action-objects li").Select(one => one.ClassName ?? string.Empty));
        Assert.Contains(
            Said(ObjectTypeNumber.Journey, "resume", dismissed),
            bar.Find(".action-objects li.grayed").TextContent,
            StringComparison.Ordinal);
        Assert.Empty(_surface.Acts);

        bar.Find(".action-preview .action-confirm").Click();

        Assert.Equal(["resume j-1"], _surface.Acts);
        Assert.Empty(bar.FindAll(".action-preview"));
        IReadOnlyList<IElement> results = [.. bar.FindAll(".action-result")];
        Assert.Equal(2, results.Count);
        Assert.Equal(
            [Acted.Taken.Word(), Acted.Refused.Word()],
            results.Select(one => one.QuerySelector(".action-outcome")!.TextContent.Trim()));
        Assert.Contains("j-1", results[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("not asked", results[1].TextContent, StringComparison.Ordinal);
        Assert.All(results, one => Assert.False(string.IsNullOrEmpty(one.GetAttribute("title"))));
    }

    [Fact]
    public void ACancelledPreviewAsksNothing()
    {
        IRenderedComponent<ActionBar> bar = On(
            Role.Operator, new XmipFailedMessageRecord(s_sending, "invoices", "j-1", 3, "refused"));

        Button(bar, "journey", "dismiss").Click();
        bar.Find(".action-preview .action-keep").Click();

        Assert.Empty(bar.FindAll(".action-preview"));
        Assert.Empty(bar.FindAll(".action-result"));
        Assert.Empty(_surface.Acts);
    }

    [Fact]
    public void AnObserverSeesEveryActionGrayedWithTheRefusal()
    {
        IRenderedComponent<ActionBar> bar = On(
            Role.Observer,
            new XmipFailedMessageRecord(s_sending, "invoices", "j-1", 3, "refused"),
            new ScopeObject(ObjectTypeNumber.Subscription, s_receiving, "edi", "active"),
            new ScopeObject(ObjectTypeNumber.EventSubscription, s_receiving, "1", "active"));

        Assert.Equal(8, bar.FindAll("button.action").Count);
        Assert.All(bar.FindAll("button.action"), button =>
        {
            Assert.Equal("true", button.GetAttribute("aria-disabled"));
            Assert.StartsWith("REFUSED:", button.GetAttribute("title"), StringComparison.Ordinal);
            Assert.Contains(
                "only an Operator acts", button.GetAttribute("title"), StringComparison.Ordinal);
        });

        Button(bar, "journey", "resume").Click();
        Assert.Empty(bar.FindAll(".action-preview"));
        Assert.Empty(_surface.Acts);
    }

    // A thing the topology draws, Fine and configured, as the test places it.
    private static TopologyNode Drawn(
        string id, string? parent, string label, TopologyNodeKind kind, string scope)
    {
        return new TopologyNode(
            id, parent, label, kind, scope, HealthState.Fine, TopologyOrigin.Configured, 0, 0,
            string.Empty);
    }
}
