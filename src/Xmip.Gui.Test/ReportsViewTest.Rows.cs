using AngleSharp.Dom;
using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A Quest taking no parameter in the Reports view, as the Firewall &amp;
/// Proxy Report (ADR-0072, amendments 2026-12-08, 2026-12-09 and
/// 2026-12-10): opened at once, a row per crossing in the one shape every
/// Report answers, each linking to itself in full, and given the publication
/// the view follows, asked once when it opens and never on a tick.
/// </summary>
public sealed partial class ReportsViewTest
{
    [Fact]
    public void AQuestTakingNoParameterIsOpenedAtOnceEachRowLinkingToItselfInFull()
    {
        string node = s_configured.WithRole("receiving");
        using SnapshotOperator followed = new(Fixture("cluster.xmip"));
        Hosting(desktop: true, node: node, followed: followed);
        ReportEntry quest = Parameterless();
        ReportProbed probed = ReportCatalog.Open(
            new ReportProbe(quest.Name, s_configured.Path)
            {
                Node = node,
                Publication = followed.Published(),
            },
            Audit);

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));

        Assert.NotNull(page.Find(".report-tally"));
        // Opened at once, with no choice to make: no Report's first level,
        // and each node offered, as for any opening.
        Assert.Empty(page.FindAll("ol.report-levels"));
        Assert.NotEmpty(page.FindAll("nav.report-nodes a.report-choice"));
        IElement[] rows = [.. page.FindAll(".report-rows .report-row")];
        Assert.Equal(probed.Rows.Count, rows.Length);
        Assert.Equal(
            probed.Rows.Select(row => (row.State, row.Name, row.Detail)),
            rows.Select(row => (
                row.QuerySelector(".report-state")!.TextContent.Trim(),
                row.QuerySelector("a.report-row-name")!.TextContent.Trim(),
                row.QuerySelector(".report-row-detail")!.TextContent.Trim())));
        Assert.All(rows, row => Assert.NotEmpty(
            row.QuerySelector("a.report-row-name")!.GetAttribute("title") ?? string.Empty));
    }

    [Fact]
    public void AProbeIsGivenThePublicationTheViewFollowsAskedOnceAndNeverOnATick()
    {
        string node = s_configured.WithRole("receiving");
        ScriptedSurface followed = new()
        {
            Publication = File.ReadAllText(Fixture("cluster.xmip")),
        };
        Hosting(desktop: true, node: node, followed: followed);
        ReportEntry quest = Parameterless();
        ReportProbed counted = ReportCatalog.Open(
            new ReportProbe(quest.Name, s_configured.Path)
            {
                Node = node,
                Publication = followed.Publication,
            },
            Audit);

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));
        page.Render();

        Assert.Equal(1, followed.PublicationsAsked);
        Assert.Equal(
            counted.Rows.Select(row => row.State),
            page.FindAll(".report-rows .report-row .report-state")
                .Select(state => state.TextContent.Trim()));
    }

    // The first Quest built that takes no parameter, as the Permission, Firewall & Proxy
    // Report.
    private ReportEntry Parameterless()
    {
        return ReportCatalog.List(Audit).Entries.First(entry => entry is
        {
            Kind: ReportKind.Quest, Available: true, Parameter: null,
        });
    }
}
