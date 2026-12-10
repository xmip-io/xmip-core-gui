using AngleSharp.Dom;
using Bunit;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Each choice of a Quest's parameter as the runtime lists it — the
/// Regulation Report's every regulation, 23 of them each a module of its own,
/// a name holding a space among them (ADR-0072, amendments 2026-12-08 and
/// 2026-12-09) — named on the web, and on the desktop a link for each that
/// probes for it by its name; the first name holding a space is probed
/// through the address and back, with a record behind a requirement said by
/// its kind. One probe is what the link needs: probing every choice and each
/// row in full probes again on every page this test keeps open. Which
/// choices there are is <c>xmip-core-report</c>'s and tested there.
/// </summary>
public sealed partial class ReportsViewTest
{
    [Fact]
    public void TheWebNamesEveryChoiceAndSaysWhereAQuestIsProbed()
    {
        Hosting(desktop: false);
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));

        string named = page.Find(".report-detail dl.subs-fields").TextContent;
        Assert.All(
            quest.Parameter!.Choices,
            choice => Assert.Contains(choice, named, StringComparison.Ordinal));
        Assert.Empty(page.FindAll("a.report-choice"));
    }

    [Fact]
    public void TheDesktopOffersEveryChoiceAndProbesOneByItsNameWithARecordBehindIt()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        IElement[] offered =
            [.. At(ScopeLink.Reports(report: quest.Name)).FindAll("a.report-choice")];
        Assert.Equal(quest.Parameter!.Choices, offered.Select(link => link.TextContent.Trim()));
        Assert.All(offered, link => Assert.Contains(
            link.TextContent.Trim(), link.GetAttribute("title"), StringComparison.Ordinal));

        IElement spaced = offered.First(
            link => link.TextContent.Trim().Contains(' ', StringComparison.Ordinal));
        IRenderedComponent<Reports> probed = At(spaced.GetAttribute("href")!);
        Assert.NotNull(probed.Find(".report-tally"));
        string[] rows =
        [
            .. probed.FindAll(".report-rows a.report-row-name")
                .Select(row => row.GetAttribute("href")!),
        ];
        Assert.NotEmpty(rows);

        string? record = null;
        foreach (string row in rows)
        {
            record = At(row).FindAll(".report-behind li")
                .Select(behind => behind.TextContent.Trim())
                .FirstOrDefault(said => said.StartsWith("record: ", StringComparison.Ordinal));
            if (record is not null)
            {
                break;
            }
        }

        Assert.NotNull(record);
    }
}
