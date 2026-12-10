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
}
