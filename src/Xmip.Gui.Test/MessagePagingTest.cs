using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The failed Messages at a Send Port, read through a surface the test
/// composes (<see cref="ScriptedSurface"/>): a page the node read empty with a
/// next place is followed until failures or the queue's end; a change of Port
/// starts again from the head; an answer that lists none is taken at its word
/// whatever the evidence names, and only a surface that cannot list falls back
/// to the evidence's Journey, at the Port's node, and not once the evidence
/// says none wait; and a Dismiss on the action bar is taken only once the
/// Operator has confirmed it.
/// </summary>
public sealed class MessagePagingTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();
    private static readonly string s_node = $"{s_names.Scope}/node/{s_names.WithRole("sending")}";
    private static readonly string s_port = s_node + "/SendPort/invoices";
    private static readonly string s_other = s_node + "/SendPort/orders";

    private readonly TestFolder _place = new("gui-paging");

    private readonly ScriptedSurface _surface = new();

    public MessagePagingTest()
    {
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", _place.Path));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    [Fact]
    public void AnEmptyPageWithANextPlaceIsFollowedToTheFailuresBeyondIt()
    {
        _surface.Listing = Pages(
            (0, [], 1_024),
            (1_024, [], 2_048),
            (2_048, [("j-late", 2_100)], null));

        IRenderedComponent<PortFailures> acts = At(s_port, "failed in its queue 1");

        Assert.Equal(["j-late"], Listed(acts));
        Assert.Equal([0ul, 1_024ul, 2_048ul], _surface.Asked);
        Assert.Empty(acts.FindAll("button.more"));
    }

    [Fact]
    public void MoreFollowsTheNextPlaceAndAChangeOfPortStartsAgainAtTheHead()
    {
        _surface.Listing = Pages(
            (0, [("j-1", 3)], 5),
            (5, [], 9),
            (9, [("j-2", 12)], null));

        IRenderedComponent<PortFailures> acts = At(s_port, "failed in its queue 2");
        Assert.Equal(["j-1"], Listed(acts));

        acts.Find("button.more").Click();
        Assert.Equal(["j-2"], Listed(acts));
        Assert.Equal([0ul, 5ul, 9ul], _surface.Asked);

        _surface.Asked.Clear();
        acts.Render(parameters =>
            parameters.Add(view => view.Record, Record(s_other, string.Empty)));
        Assert.Equal(0ul, _surface.Asked[0]);
        Assert.Equal(["j-1"], Listed(acts));
    }

    [Fact]
    public void AnAnswerThatListsNoneOffersNothingWhateverTheEvidenceNames()
    {
        _surface.Listing = Pages((0, [], null));

        IRenderedComponent<PortFailures> acts =
            At(s_port, "failed in its queue 1; the Message of the Journey j-old failed: refused");

        Assert.Empty(acts.FindAll(".message-acts"));
    }

    [Fact]
    public void ASurfaceThatCannotListOffersTheEvidencesMessageOnlyWhileOneWaits()
    {
        _surface.Listing = null;

        Assert.Equal(
            ["j-old"],
            Listed(At(
                s_port,
                "failed in its queue 1; the Message of the Journey j-old failed: refused")));
        Assert.Equal(
            ["j-old"],
            Listed(At(
                s_port, "sent 1, failed 1; the Message of the Journey j-old failed: refused")));
        Assert.Empty(
            At(s_port, "failed in its queue 0; the Message of the Journey j-old failed: refused")
                .FindAll(".message-acts"));
    }

    [Fact]
    public void StorageThatDoesNotAnswerIsSaidAndNothingIsOffered()
    {
        _surface.Listing = (scope, _) => FailedMessageReader.Read(
            scope, () => throw new InvalidOperationException("Xmip Storage is not open"));

        IRenderedComponent<PortFailures> acts =
            At(s_port, "failed in its queue 1; the Message of the Journey j-old failed: refused");

        Assert.Equal(
            $"FAILED: the Messages that failed at {s_port} could not be read: "
                + "Xmip Storage is not open",
            acts.Find(".message-unanswered").TextContent);
        Assert.Empty(Listed(acts));
        Assert.Empty(acts.FindAll("button"));
    }

    [Fact]
    public void TheEvidencesMessageIsTheJourneyAtThePortsNodeTheBarActsOn()
    {
        _surface.Listing = null;
        IRenderedComponent<PortFailures> acts =
            At(s_port, "failed in its queue 1; the Message of the Journey j-old failed: refused");

        acts.Find(".message-failed input.pick").Change(true);
        acts.Find(".action-bar button[data-action=resume]").Click();
        Assert.Contains(
            s_names.WithRole("sending"), acts.Find(".action-preview .action-node").TextContent,
            StringComparison.Ordinal);
        acts.Find(".action-preview .action-confirm").Click();

        Assert.Equal(["resume j-old"], _surface.Acts);
    }

    [Fact]
    public void ADismissNamesTheJourneyAndIsTakenOnlyOnceConfirmed()
    {
        _surface.Listing = Pages((0, [("j-1", 3)], null));
        IRenderedComponent<PortFailures> acts = At(s_port, "failed in its queue 1");

        acts.Find(".message-failed input.pick").Change(true);
        acts.Find(".action-bar button[data-action=dismiss]").Click();
        Assert.Empty(_surface.Acts);
        Assert.Contains(
            "j-1", acts.Find(".action-preview .action-objects").TextContent,
            StringComparison.Ordinal);
        Assert.Equal("Dismiss", acts.Find(".action-preview .action-confirm").TextContent.Trim());

        acts.Find(".action-preview .action-keep").Click();
        Assert.Empty(acts.FindAll(".action-preview"));
        Assert.Empty(_surface.Acts);

        Bar.Take(acts, "dismiss");
        Assert.Equal(["dismiss j-1"], _surface.Acts);
        Assert.Equal(
            "taken", acts.Find(".action-result .action-outcome").TextContent.Trim());

        Bar.Take(acts, "resume");
        Assert.Equal(["dismiss j-1", "resume j-1"], _surface.Acts);
    }

    private IRenderedComponent<PortFailures> At(string scope, string evidence)
    {
        return Render<PortFailures>(parameters => parameters
            .Add(view => view.Surface, _surface)
            .Add(view => view.Record, Record(scope, evidence)));
    }

    private static HealthRecord Record(string scope, string evidence)
    {
        return new HealthRecord(scope, HealthState.Fine, 0, evidence, DateTimeOffset.UnixEpoch);
    }

    private static List<string> Listed(IRenderedComponent<PortFailures> acts)
    {
        return
        [
            .. acts.FindAll(".message-failed").Select(row => row.GetAttribute("data-journey")!),
        ];
    }

    // Each place's page: the Messages found there and the next place.
    private static Func<string, ulong, XmipFailedMessageList> Pages(
        params (ulong From, (string Journey, ulong Place)[] Found, ulong? Next)[] pages)
    {
        return (_, from) =>
        {
            (ulong _, (string Journey, ulong Place)[] found, ulong? next) =
                pages.Single(page => page.From == from);

            return new XmipFailedMessageList(
                [
                    new XmipFailedMessagePort(
                        s_node,
                        "invoices",
                        (ulong)pages.Sum(page => page.Found.Length),
                        next,
                        [
                            .. found.Select(failed => new XmipFailedMessageRecord(
                                s_node, "invoices", failed.Journey, failed.Place, "refused")),
                        ]),
                ]);
        };
    }
}
