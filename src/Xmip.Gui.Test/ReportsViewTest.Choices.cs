using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Each choice of a Quest's parameter as the runtime lists it — the
/// Regulation Report's every regulation, 23 of them each a module of its own,
/// a name holding a space among them (ADR-0072, amendments 2026-12-08 and
/// 2026-12-09) — selectable on the web and desktop, a configured host
/// probing for it by its name; the first name holding a space is probed
/// through the address and back, with a record behind a requirement said by
/// its kind. One probe is what the link needs: probing every choice and each
/// row in full probes again on every page this test keeps open. Which
/// choices there are is <c>xmip-core-report</c>'s and tested there.
/// </summary>
public sealed partial class ReportsViewTest
{
    [Fact]
    public void TheWebOffersEveryChoiceAndSaysWhereAQuestIsProbed()
    {
        Hosting(desktop: false);
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));

        IElement[] offered = [.. page.FindAll("a.report-choice")];
        Assert.Equal(quest.Parameter!.Choices, offered.Select(link => link.TextContent.Trim()));
        Assert.Equal(quest.Parameter.Choices.Count,
            page.FindAll(".report-selection input[type='checkbox']").Count);
        Assert.True(page.Find("button.report-run").HasAttribute("disabled"));
        IElement spaced = offered.First(
            link => link.TextContent.Trim().Contains(' ', StringComparison.Ordinal));
        IRenderedComponent<Reports> selected = At(spaced.GetAttribute("href")!);
        Assert.Equal(spaced.TextContent.Trim(),
            selected.Find("a.report-choice[aria-current='page']").TextContent.Trim());
        Assert.NotEmpty(selected.Find(".report-where").TextContent);
        Assert.Empty(selected.FindAll(".report-tally"));
    }

    [Fact]
    public void TheDesktopOffersEveryChoiceAndProbesOneByItsNameWithARecordBehindIt()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        IElement[] offered =
            [.. At(ScopeLink.Reports(report: quest.Name))
                .FindAll(".report-selection a.report-choice")];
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

    [Fact]
    public void SomeOrAllRegulationsCanBeSelectedAndOnlyTheChosenOnesRun()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ReportEntry quest = Probing(ReportCatalog.List(Audit));
        IRenderedComponent<Reports> page = At(ScopeLink.Reports(report: quest.Name));

        page.Find("button[title='Select every choice for the next run']").Click();
        Assert.All(page.FindAll(".report-selection input[type='checkbox']"), checkbox =>
            Assert.True(checkbox.HasAttribute("checked")));
        page.Find("button[title='Clear the selection']").Click();
        Assert.All(page.FindAll(".report-selection input[type='checkbox']"), checkbox =>
            Assert.False(checkbox.HasAttribute("checked")));

        page.FindAll(".report-selection input[type='checkbox']")[0].Change(true);
        page.FindAll(".report-selection input[type='checkbox']")[1].Change(true);
        page.Find("button.report-run").Click();

        page.WaitForAssertion(() =>
        {
            Assert.Equal(2, page.FindAll(".report-batch-result").Count);
            Assert.Equal("2 of 2 completed", page.Find(".report-run-status").TextContent.Trim());
        });
        Assert.Equal(quest.Parameter!.Choices.Take(2),
            page.FindAll(".report-batch-result .report-tally")
                .Select(tally => tally.QuerySelectorAll("dd")[1].TextContent.Trim()));
    }

    [Fact]
    public async Task AStopFinishesTheCurrentProbeAndStartsNoOtherAsync()
    {
        ReportEntry entry = Probing(ReportCatalog.List(Audit));
        TaskCompletionSource<(ReportProbed? Report, string? Refusal)> held =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        CancellationToken observed = default;
        Task<(ReportProbed? Report, string? Refusal)> ProbeAsync(
            string choice, CancellationToken cancellationToken)
        {
            Assert.Contains(choice, entry.Parameter!.Choices);
            calls++;
            observed = cancellationToken;
            return held.Task;
        }

        IRenderedComponent<ReportSelection> page = Render<ReportSelection>(parameters => parameters
            .Add(view => view.Entry, entry).Add(view => view.ProbeAsync, ProbeAsync));
        await page.Find("button[title='Select every choice for the next run']")
            .ClickAsync(new MouseEventArgs());
        Task running = page.Find("button.report-run").ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(1, calls));

        await page.Find("button.report-stop").ClickAsync(new MouseEventArgs());
        Assert.True(observed.IsCancellationRequested);
        held.SetResult((null, "REFUSED: test probe declined this regulation."));
        await running;

        Assert.Equal(1, calls);
        Assert.Single(page.FindAll(".report-batch-result"));
        Assert.Contains("stopped", page.Find(".report-run-status").TextContent,
            StringComparison.Ordinal);
        Assert.Contains("test probe declined", page.Find(".report-batch-result").TextContent,
            StringComparison.Ordinal);
    }
}
