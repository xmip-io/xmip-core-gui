using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Every Message that failed at a Send Port, listed at the Port's scope, each
/// its Journey selected for the one action bar (runtime-model.md section 13;
/// ADR-0013; ADR-0052, amendment 2026-12-09): the Monitor's drill at the
/// Port, over a publication of the test cluster whose sending node published
/// one Port with two failed Messages, one whose evidence names a Journey the
/// publication lists none for, and one without. Each Message listed with
/// why; the Journey's Resume and Dismiss on the bar for an Operator, each
/// previewed, confirmed and declined by the snapshot, which is never acted on
/// (ADR-0014, amendment 2026-11-13); both grayed for an Observer; nothing
/// where the publication lists none, whatever Journey the evidence names;
/// nothing at a Port with no failed Message; and every action in the host's
/// audit as <c>journey.resume</c> or <c>journey.dismiss</c>, as the caller
/// the browser proved and never the host's account; a caller nothing proved
/// sees both grayed and the gate takes none.
/// </summary>
public sealed partial class PortFailuresViewTest : BunitContext
{
    private const string First = "01928f6e-7c1a-7d3e-9a4b-5c6d7e8f9a0b";
    private const string Second = "01928f6e-7c1a-7d3e-9a4b-5c6d7e8f9a0c";
    private const string Named = "01928f6e-7c1a-7d3e-9a4b-5c6d7e8f9a0d";

    // The caller the runtime proved, this process's account, which every act is taken
    // and audited as (ADR-0009, amendments 2026-10-06 and 2026-11-01).
    private static readonly string s_proven = RoleAssignment.ProcessCaller()?.Name ?? "nobody";

    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_sender = s_names.WithRole("sending");
    private static readonly string s_sending = $"{s_names.Scope}/node/{s_sender}";
    private static readonly string s_failing = $"{s_sending}/SendPort/invoices";
    private static readonly string s_evidenced = $"{s_sending}/SendPort/audit";
    private static readonly string s_fine = $"{s_sending}/SendPort/orders";

    private readonly TestFolder _place = new("gui-journey");

    public PortFailuresViewTest()
    {
        string snapshot = _place.Inside($"{s_names.Name}-snapshot.xmip");
        File.WriteAllText(
            snapshot,
            $"node = \"{s_names.Scope}\"\n"
            + Record(
                s_failing,
                "Send Port; sent 4, failed 2, waiting 0, failed in its queue 2; the Message of the "
                + $"Journey {Second} failed: every Send Location failed its tries")
            + Record(
                s_evidenced,
                $"Send Port; sent 1, failed 1, waiting 0; the Message of the Journey {Named} "
                + "failed: refused")
            + Record(s_fine, "Send Port; sent 4, failed 0, waiting 0, failed in its queue 0")
            + $"\n[[failed_messages]]\nnode = \"{s_sending}\"\nsend_port = \"invoices\"\n"
            + "count = 2\nblocked = true\n"
            + $"\n[[failed_messages.messages]]\njourney = \"{First}\"\nsequence = 3\n"
            + "reason = \"invoices: the far end refused it\"\n"
            + $"\n[[failed_messages.messages]]\njourney = \"{Second}\"\nsequence = 8\n"
            + "reason = \"invoices: every Send Location failed its tries\"\n");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(snapshot)));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    private string Audited => _place.Inside("audit");

    private static string Record(string scope, string evidence)
    {
        return $"[[records]]\nscope = \"{scope}\"\nstate = \"fine\"\nseverity = 0\n"
            + $"evidence = \"{evidence}\"\nobserved_unix_nanos = 1789111688000000000\n";
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    private IRenderedComponent<Cluster> At(string scope, Role role, bool proven = true)
    {
        Services.AddSingleton(_ =>
            new RoleContext(role, proven ? RoleAssignment.ProcessCaller() : null));
        Services.GetRequiredService<NavigationManager>().NavigateTo(ScopeLink.Monitor(scope));
        return Render<Cluster>();
    }

    // A name as a TOML basic string writes it: a backslash escaped.
    private static string InToml(string name)
    {
        return name.Replace("\\", "\\\\", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> Listed(IRenderedComponent<Cluster> page)
    {
        return
        [
            .. page.FindAll(".message-failed").Select(row => row.GetAttribute("data-journey")!),
        ];
    }

    // Select the failed Message at `row` for the action bar, or let it go.
    private static void Pick(IRenderedComponent<Cluster> page, int row, bool on)
    {
        page.FindAll(".message-failed input.pick")[row].Change(on);
    }

    [Fact]
    public void AnOperatorResumesOrDismissesEachSelectedJourneyAndEachIsAudited()
    {
        IRenderedComponent<Cluster> page = At(s_failing, Role.Operator);

        Assert.Equal([First, Second], Listed(page));
        Assert.Contains(
            "2 Messages failed", page.Find(".message-acts").TextContent, StringComparison.Ordinal);
        Assert.Contains(
            "invoices: the far end refused it", page.FindAll(".message-failed")[0].TextContent,
            StringComparison.Ordinal);
        Assert.Equal(
            PortFailures.BlockedSaid, page.Find(".message-blocked").TextContent.Trim());
        Assert.Empty(page.FindAll(".action-bar"));

        Pick(page, 0, true);
        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(page, "journey"));
        Assert.All(
            page.FindAll(".action-bar button.action"),
            button => Assert.Equal("false", button.GetAttribute("aria-disabled")));
        Bar.Take(page, "resume");

        Pick(page, 0, false);
        Pick(page, 1, true);
        page.Find(".action-bar button[data-action=dismiss]").Click();
        // Dismiss is for good: its preview names the Journey before anything
        // more is asked — only the Resume taken above, so far.
        IElement preview = page.Find(".action-preview");
        Assert.Contains(Second, preview.TextContent, StringComparison.Ordinal);
        Assert.Equal([$"journey.resume {First}"], ActsAsked.Of(Audited, s_sender, "journey"));
        page.Find(".action-preview .action-confirm").Click();

        Assert.Equal(
            [$"journey.resume {First}", $"journey.dismiss {Second}"],
            ActsAsked.Of(Audited, s_sender, "journey"));
        Assert.Contains(
            SnapshotOperator.NotActed, page.Find(".action-result .action-said").TextContent,
            StringComparison.Ordinal);

        string audit = File.ReadAllText(Path.Combine(Audited, "audit.toml"));
        Assert.Contains("action = \"journey.resume\"", audit, StringComparison.Ordinal);
        Assert.Contains("action = \"journey.dismiss\"", audit, StringComparison.Ordinal);
        Assert.Contains($"\"journey\" = \"{First}\"", audit, StringComparison.Ordinal);
        Assert.Contains($"\"journey\" = \"{Second}\"", audit, StringComparison.Ordinal);
        Assert.Equal(
            [InToml(s_proven)],
            WhoSaid().Matches(audit).Select(said => said.Groups[1].Value).Distinct());
    }

    [Fact]
    public void ACallerNothingProvedSeesEveryActionGrayedAndTheGateRefusesOneThatArrives()
    {
        IRenderedComponent<Cluster> page = At(s_failing, Role.Observer, proven: false);
        using RoleContext unproven = new(Role.Observer, null);

        Pick(page, 0, true);
        Assert.All(page.FindAll(".action-bar button.action"), button =>
        {
            Assert.Equal("true", button.GetAttribute("aria-disabled"));
            Assert.Equal(ActSaid.MayNot(unproven), button.GetAttribute("title"));
        });

        ActionDeclared resume = RuntimeLibrary.Rules.Actions.Named(
            ObjectTypeNumber.Journey, "resume")
            ?? throw new InvalidOperationException("the runtime declares no Resume");
        using RoleContext operatorUnproven = new(Role.Operator, null);
        ObjectActed refused = Assert.Single(new GatedOperator(
                Services.GetRequiredService<ClusterSurfaces>().First,
                operatorUnproven,
                Services.GetRequiredService<ProgramAudit>())
            .Act(
                resume.Id,
                [new XmipFailedMessageRecord(s_sending, "invoices", First, 3, string.Empty)],
                s_proven,
                caller: null));

        Assert.False(refused.Applied);
        Assert.StartsWith("REFUSED. Nothing proved", refused.Said, StringComparison.Ordinal);
        Assert.Empty(ActsAsked.Of(Audited, s_sender, "journey"));
    }

    [GeneratedRegex("^\"who\" = \"([^\"]*)\"$", RegexOptions.Multiline)]
    private static partial Regex WhoSaid();

    [Fact]
    public void AnObserverIsShownTheMessagesAndTheirActionsGrayed()
    {
        IRenderedComponent<Cluster> page = At(s_failing, Role.Observer);

        Assert.Equal([First, Second], Listed(page));
        Pick(page, 1, true);
        Assert.Equal(["Resume", "Dismiss"], Bar.Actions(page, "journey"));
        Assert.All(
            page.FindAll(".action-bar button.action"),
            button => Assert.Equal("true", button.GetAttribute("aria-disabled")));
        Assert.Empty(ActsAsked.Of(Audited, s_sender, "journey"));
    }

    [Fact]
    public void APublicationThatListsNoneAtAPortOffersNoActionWhateverItsEvidenceNames()
    {
        IRenderedComponent<Cluster> page = At(s_evidenced, Role.Operator);

        Assert.Empty(Listed(page));
        Assert.Empty(page.FindAll(".message-acts"));
        Assert.Empty(ActsAsked.Of(Audited, s_sender, "journey"));
    }

    [Fact]
    public void APortWithNoFailedMessageOffersNoAction()
    {
        IRenderedComponent<Cluster> page = At(s_fine, Role.Operator);

        Assert.Single(page.FindAll(".drill-leaf"));
        Assert.Empty(page.FindAll(".message-acts"));
    }
}
