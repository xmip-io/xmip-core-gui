using AngleSharp.Dom;
using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A probed Report's rows in the Reports view (ADR-0072, amendment
/// 2026-12-08): shown under the columns the Quest names, each heading's
/// tooltip what its column means and each row's what the runtime says of
/// it; a Quest taking no parameter, as the Firewall Report, probed at once,
/// its rows already in full and linking nowhere further.
/// </summary>
public sealed partial class ReportsViewTest
{
    [Fact]
    public void TheTallyAndTheRowsAreHeadedInTheRuntimesWords()
    {
        string node = Configured.WithRole("storage");
        Hosting(desktop: true, node: node);
        ReportEntry quest = Probing(ReportCatalog.List(Audit));
        string choice = quest.Parameter!.Choices[0];
        ReportProbe probe = new(quest.Name, Configured.Path) { Parameter = choice, Node = node };
        ReportProbed probed = ReportCatalog.Open(probe, Audit);

        IRenderedComponent<Reports> page = At(
            ScopeLink.Reports(report: quest.Name, parameter: choice));

        Assert.Equal(
            probed.Tally.Select(count => (count.State, $"{count.Count}")),
            page.FindAll(".report-tally dt.report-count").Select(state => (
                state.TextContent.Trim(), state.NextElementSibling!.TextContent.Trim())));
        IElement[] headings = [.. page.FindAll(".report-rows .subs-head span")];
        Assert.Equal(
            probed.Columns.Select(column => (column.Heading, column.Means)),
            headings.Select(heading => (
                heading.TextContent.Trim(), heading.GetAttribute("title") ?? string.Empty)));
        Assert.Equal(probed.Row, page.Find(".report-rows").GetAttribute("aria-label"));
    }

    [Fact]
    public void AQuestTakingNoParameterIsProbedAtOnceItsRowsInFullEachExplainingItself()
    {
        string node = Configured.WithRole("receiving");
        using SnapshotOperator followed = new(Fixture("cluster.xmip"));
        Hosting(desktop: true, node: node, followed: followed);
        ReportEntry quest = ReportCatalog.List(Audit).Entries.First(entry => entry is
        {
            Kind: ReportKind.Quest, Available: true, Parameter: null, Levels.Count: 2,
        });
        ReportProbed probed = ReportCatalog.Open(
            new ReportProbe(quest.Name, Configured.Path)
            {
                Node = node,
                Publication = followed.Published(),
            },
            Audit);

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));

        Assert.NotNull(page.Find(".report-tally"));
        // Probed at once, with no choice to make: no Report's first level,
        // and each node offered, as for any probe.
        Assert.Empty(page.FindAll("ol.report-levels"));
        Assert.NotEmpty(page.FindAll("nav.report-nodes a.report-choice"));
        IElement[] rows = [.. page.FindAll(".report-rows .report-row")];
        Assert.Equal(probed.Rows.Count, rows.Length);
        Assert.Empty(page.FindAll(".report-rows a.report-row-name"));
        Assert.All(rows, row =>
        {
            Assert.NotEmpty(row.GetAttribute("title") ?? string.Empty);
            Assert.Equal(probed.Columns.Count, row.QuerySelectorAll("span").Length);
            Assert.All(row.QuerySelectorAll("span"), cell =>
                Assert.NotEmpty(cell.GetAttribute("title") ?? string.Empty));
        });
        Assert.Equal(probed.Rows[0].Says, rows[0].GetAttribute("title"));
    }

    [Fact]
    public void AProbeIsGivenThePublicationTheViewFollowsAskedOnceAndNeverOnATick()
    {
        string node = Configured.WithRole("receiving");
        ScriptedSurface followed = new()
        {
            Publication = File.ReadAllText(Fixture("cluster.xmip")),
        };
        Hosting(desktop: true, node: node, followed: followed);
        ReportEntry quest = ReportCatalog.List(Audit).Entries.First(entry => entry is
        {
            Kind: ReportKind.Quest, Available: true, Parameter: null, Levels.Count: 2,
        });
        ReportProbed counted = ReportCatalog.Open(
            new ReportProbe(quest.Name, Configured.Path)
            {
                Node = node,
                Publication = followed.Publication,
            },
            Audit);

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));
        page.Render();

        Assert.Equal(1, followed.PublicationsAsked);
        Assert.Equal(
            counted.Rows.Select(row => row.Says),
            page.FindAll(".report-rows .report-row").Select(row => row.GetAttribute("title")));
    }
}
