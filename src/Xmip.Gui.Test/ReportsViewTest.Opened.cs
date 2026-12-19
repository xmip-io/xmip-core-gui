using AngleSharp.Dom;
using Bunit;
using Xmip.Abi.Operate;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Every Quest taking no parameter opened at its own address (ADR-0072,
/// amendments 2026-12-09 and 2026-12-10): the Firewall &amp; Proxy Report, and
/// the Security, Resilience and Dependency Reports reading the cluster's file
/// whole, each with its tally and its rows headed in the runtime's words.
/// </summary>
public sealed partial class ReportsViewTest
{
    // Every Quest the runtime opens with no parameter to choose opens as its
    // address names it: the tally, and a row at least, headed by its own word
    // for a row.
    [Fact]
    public void EveryQuestOpenedWithNoChoiceShowsItsRowsOnTheClusterFile()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ReportEntry[] plain =
        [
            .. ReportCatalog.List(Audit).Entries.Where(
                entry => entry is { Kind: ReportKind.Quest, Opens: true, Parameter: null }),
        ];
        Assert.NotEmpty(plain);

        foreach (ReportEntry entry in plain)
        {
            IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: entry.Name));

            Assert.NotNull(page.Find(".report-tally"));
            Assert.NotEmpty(page.FindAll(".report-rows a.report-row-name"));
            Assert.Equal(
                entry.Row,
                page.FindAll(".report-rows .subs-head span").Skip(1).First()
                    .TextContent.Trim());
        }
    }
    [Fact]
    public void AQuickReportTheRuntimeReadsOpensHereAndSaysItWasRead()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));

        // With no parameter to choose, each is read at once: one of what a
        // running node publishes is refused in why, the test cluster's node
        // running nowhere here; the first that reads the configuration alone
        // says it was read.
        IRenderedComponent<Reports>? page = null;
        ReportEntry read = Reading(ReportCatalog.List(Audit)).First(entry =>
        {
            page = At(ScopeLink.Reports(report: entry.Name));
            IElement? refused =
                page.FindAll("p.subs-said.refused") is [IElement first, ..] ? first : null;

            if (refused is null)
            {
                return true;
            }

            Assert.Contains("the selected cluster has published no data", refused.TextContent,
                StringComparison.Ordinal);
            return false;
        });
        IRenderedComponent<Reports> opened = page!;
        Assert.NotNull(opened.Find(".report-tally"));
        Assert.StartsWith(
            "read in ", opened.Find(".report-probed h2 small").TextContent.Trim(),
            StringComparison.Ordinal);

        // The list links it here, never at another view.
        IElement listed = Rows(At("/reports")).Single(
            row => row.QuerySelector(".report-name")!.TextContent.Trim() == read.Name);
        Assert.Equal(
            ScopeLink.Reports(report: read.Name),
            listed.QuerySelector("a.report-name")!.GetAttribute("href"));
    }

}
