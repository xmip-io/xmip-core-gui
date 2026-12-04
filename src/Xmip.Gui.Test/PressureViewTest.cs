using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The pressure on what a node bounds, as the views the web, the Desktop and
/// the phone share show it (ADR-0076 clause 5): beside a row's six figures,
/// each figure published with its meaning as its tooltip — the runtime's
/// words (<c>observe::Figure</c>'s description), none of the view's own —
/// and a pressure mood a row of the drill like any other, what the mood
/// means and its evidence the mood's tooltip, the evidence said beneath it
/// too, so the drill goes from a Stressed resource to the figures that made
/// it so.
/// </summary>
public sealed class PressureViewTest : BunitContext
{
    private const string Why = "holds 40 of 48 threads";

    private static readonly TestCluster Names = TestCluster.Read();
    private static readonly string Node =
        $"{Names.Scope}/node/{Names.WithRole("sending")}";
    private static readonly string Pool = $"{Node}/pressure/send-pool";

    // The mood's tooltip: what Stressed means, the runtime's words, then the
    // evidence on a line of its own.
    private static string Tooltip => $"{English.Meaning(HealthState.Stressed)}\n{Why}";

    private readonly TestFolder _place = new("gui-pressure");

    public PressureViewTest()
    {
        string snapshot = _place.Inside($"{Names.Name}-snapshot.xmip");
        File.WriteAllText(snapshot, $"""
            node = "{Names.Scope}"

            [[records]]
            scope = "{Pool}"
            state = "stressed"
            severity = 83
            evidence = "{Why}"
            observed_unix_nanos = 1789111688000000000

            [[counts]]
            counted = "threads"
            value = 40
            scope = "{Pool}"

            [[counts]]
            counted = "threads_most"
            value = 48
            scope = "{Pool}"

            [[counts]]
            counted = "room_bytes"
            value = 7000
            scope = "{Node}/storage"
            """);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(snapshot)));
        Services.AddSingleton(new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void ABranchSaysItsPressureEachFigureWithItsMeaningAsItsTooltip()
    {
        Address(ScopeLink.Monitor($"{Node}/pressure"));
        IRenderedComponent<Cluster> page = Render<Cluster>();

        AngleSharp.Dom.IElement pool = page.Find("section.drill a.branch");
        List<(string Text, string? Title)> figures =
        [
            .. pool.QuerySelectorAll(".pressure-figure")
                .Select(figure => (figure.TextContent, figure.GetAttribute("title"))),
        ];

        Assert.Equal(
            [
                ("threads 40", English.Meaning(Counted.Threads)),
                ("threads_most 48", English.Meaning(Counted.ThreadsMost)),
            ],
            figures);
        Assert.All(figures, figure => Assert.False(string.IsNullOrEmpty(figure.Title)));
        Assert.Equal(Tooltip, pool.QuerySelector(".worst")?.GetAttribute("title"));
    }

    [Fact]
    public void TheDrillEndsAtTheStressedResourceWithItsEvidenceAndItsFigures()
    {
        Address(ScopeLink.Monitor(Pool));
        AngleSharp.Dom.IElement leaf = Render<Cluster>().Find("section.drill .drill-leaf");

        AngleSharp.Dom.IElement? mood = leaf.QuerySelector(".worst");
        Assert.Contains("stressed", mood?.TextContent ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal(Tooltip, mood?.GetAttribute("title"));
        Assert.Contains(
            Why,
            leaf.QuerySelector(".evidence")?.TextContent ?? string.Empty,
            StringComparison.Ordinal);
        Assert.Equal(2, leaf.QuerySelectorAll(".pressure-figure").Length);
    }

    [Fact]
    public void ANodesRowSaysThePressureRolledUpBeneathIt()
    {
        IRenderedComponent<Cluster> page = Render<Cluster>();

        AngleSharp.Dom.IElement row = page.FindAll("section.nodes .row")
            .Single(row => row.QuerySelector(".pressure") is not null);

        Assert.Contains(
            row.QuerySelectorAll(".pressure-figure"),
            figure => figure.TextContent == "room_bytes 7,000"
                && figure.GetAttribute("title") == English.Meaning(Counted.RoomBytes));
    }

    private void Address(string uri)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(uri);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _place.Dispose();
    }
}
