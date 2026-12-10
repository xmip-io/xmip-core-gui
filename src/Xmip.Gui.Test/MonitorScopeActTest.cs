using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The Monitor's Pause and Resume, a scope's acts, which stay the operator
/// boundary's (ADR-0052, amendment 2026-12-09, clause 8). The demo of
/// 2026-12-09 found them on the node rows in a grid track of no width
/// (StylesheetTest), and the answer dropped, so a press the node refused said
/// nothing. Each says what it does as its tooltip and what came of it above
/// the rows of its section, a refusal in red; over the snapshot itself,
/// which is never acted on, each is grayed in its words, and for an Observer
/// in the gate's, and a press asks nothing. Rendered over the surface
/// library's cluster fixture, as an Operator unless a test says otherwise.
/// </summary>
public sealed class MonitorScopeActTest : BunitContext
{
    private static readonly string s_fixture =
        Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");

    private readonly TestFolder _place = new("gui-monitor-acts");

    public MonitorScopeActTest()
    {
        Services.AddSingleton(_ => new RoleContext(Role.Operator, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Audited));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    private string Audited => _place.Inside("audit");

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }

    [Fact]
    public void ANodesPauseSaysWhatItDoesAndThenWhatTheNodeAnswered()
    {
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(s_fixture)));
        IRenderedComponent<Cluster> page = Render<Cluster>();
        Assert.Empty(page.FindAll(".subs-said"));

        IElement pause = NodeActs(page).First(act => act.TextContent.Trim() == "Pause");
        Assert.Equal("false", pause.GetAttribute("aria-disabled"));
        Assert.StartsWith(
            "Pause everything at and beneath ", pause.GetAttribute("title"),
            StringComparison.Ordinal);

        pause.Click();

        // Asked through the one gate, and the snapshot's refusal said above
        // the node rows, in red; nothing said above the rows needing
        // attention, where it was not pressed.
        Assert.Equal(["pause"], Asked());
        IElement said = page.Find("section.nodes .subs-said");
        Assert.Contains("refused", said.ClassList);
        Assert.StartsWith("REFUSED: ", said.TextContent.Trim(), StringComparison.Ordinal);
        Assert.Contains("cannot be paused", said.TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("section.list .subs-said"));
    }

    [Fact]
    public void OverTheSnapshotItselfPauseIsGrayedInItsWordsAndNothingIsAsked()
    {
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(s_fixture)));
        IRenderedComponent<Cluster> page = Render<Cluster>();
        IReadOnlyList<IElement> acts = NodeActs(page);

        Assert.NotEmpty(acts);
        Assert.All(acts, act =>
        {
            Assert.Equal("true", act.GetAttribute("aria-disabled"));
            Assert.Contains("grayed", act.ClassList);
            Assert.Equal(SnapshotOperator.NotActed, act.GetAttribute("title"));
        });

        acts[0].Click();

        Assert.Empty(Asked());
        Assert.Empty(page.FindAll(".subs-said"));
    }

    [Fact]
    public void AnObserverSeesPauseGrayedInTheGatesWordsAndNothingIsAsked()
    {
        // Every role sees every act, as on the action bar; an Observer's is
        // grayed with the gate's refusal, over a surface that would ask.
        using RoleContext observer = new(Role.Observer, RoleAssignment.ProcessCaller());
        Services.AddSingleton(observer);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new AskingSnapshot(s_fixture)));
        IRenderedComponent<Cluster> page = Render<Cluster>();
        IReadOnlyList<IElement> acts = NodeActs(page);

        Assert.NotEmpty(acts);
        Assert.All(acts, act =>
        {
            Assert.Equal("true", act.GetAttribute("aria-disabled"));
            Assert.Contains("grayed", act.ClassList);
            Assert.Equal(ActSaid.MayNot(observer), act.GetAttribute("title"));
        });

        acts[0].Click();

        Assert.Empty(Asked());
        Assert.Empty(page.FindAll(".subs-said"));
    }

    private static IReadOnlyList<IElement> NodeActs(IRenderedComponent<Cluster> page)
    {
        return page.FindAll("section.nodes .row button.act");
    }

    // Each scope act the gate was asked, oldest first, by its word.
    private string[] Asked()
    {
        return File.Exists(Path.Combine(Audited, "audit.toml"))
            ?
            [
                .. new ProgramAudit("Xmip.Gui.Test", Audited)
                    .Read(new AuditQuery { Order = "ascending" })
                    .Records
                    .Where(record => record.Action == GatedOperator.AuditAction)
                    .Select(record => record.Properties["act"]),
            ]
            : [];
    }
}
