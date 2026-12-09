using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// A Report opened, and what refuses one (ADR-0072, amendment 2026-12-09):
/// the tally and the rows headed in the runtime's words, every Report taking
/// no parameter opened at its own address — the Security, Resilience and
/// Dependency Reports, reading the cluster's file whole, among them — and a
/// runtime that carries none, or a name or a choice that is none, said in
/// the runtime's words.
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
        string[] headed = [probed.Row, probed.Detail];
        Assert.Equal(
            headed,
            page.FindAll(".report-rows .subs-head span").Skip(1)
                .Select(head => head.TextContent.Trim()));
        Assert.StartsWith(
            $"{probed.Done} in ",
            page.Find(".report-probed h2 small").TextContent.Trim(),
            StringComparison.Ordinal);
    }

    // Every Report the runtime opens with no parameter to choose — those
    // reading the cluster's file whole among them (ADR-0072, amendment
    // 2026-12-09) — opens as its address names it: the tally, and a row at
    // least, headed by its own word for a row.
    [Fact]
    public void EveryReportOpenedWithNoChoiceShowsItsRowsOnTheClusterFile()
    {
        Hosting(desktop: true, node: Configured.WithRole("storage"));
        ReportEntry[] plain =
        [
            .. ReportCatalog.List(Audit).Entries
                .Where(entry => entry is { Opens: true, Parameter: null }),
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
    public void ARuntimeThatCarriesNoReportsIsSaidInItsWords()
    {
        // The phone: a remote build, which refuses section 25 in words.
        const string Refusal = "REFUSED: this runtime is a remote build, which has no Reports.";
        Hosting(desktop: false);
        Services.AddSingleton(new ReportHosting(
            () => throw new InvalidOperationException(Refusal), null));

        IRenderedComponent<Reports> page = At("/reports");

        Assert.Equal(
            $"NATIVE — the Reports cannot be read here: {Refusal}",
            page.Find("p.subs-said").TextContent.Trim());
        Assert.Empty(Rows(page));
    }

    [Fact]
    public void ARefusalIsSaidInWords()
    {
        Hosting(desktop: true, node: Configured.WithRole("storage"));
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        foreach (string address in (string[])
            [
                ScopeLink.Reports(report: "no Report of this name"),
                ScopeLink.Reports(report: quest.Name, parameter: "no choice of this name"),
            ])
        {
            IRenderedComponent<Reports> page = At(address);

            Assert.StartsWith(
                "REFUSED", page.Find("p.subs-said.refused").TextContent.Trim(),
                StringComparison.Ordinal);
            Assert.Empty(page.FindAll(".report-tally"));
        }

        // A name that is none is the runtime's to refuse, naming those there
        // are, in the same sentence every surface says.
        string said = Assert.Throws<InvalidOperationException>(
            () => ReportCatalog.Named(Audit, "no Report of this name")).Message;
        Assert.Equal(
            said,
            At(ScopeLink.Reports(report: "no Report of this name"))
                .Find("p.subs-said.refused").TextContent.Trim());
    }
}
