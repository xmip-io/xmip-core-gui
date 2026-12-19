using System.Diagnostics.CodeAnalysis;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// Each host the Reports view opens in, and what it says where it cannot
/// open one: a web host opening on the cluster's file its gui.toml names
/// (ADR-0072, amendment 2026-12-09), one that names none saying where a
/// Report is opened, a runtime that carries no Reports and a refusal, each
/// said in the runtime's words.
/// </summary>
public sealed partial class ReportsViewTest
{
    [Fact]
    public void AWebHostOpensItsReportsOnTheClusterFileItsGuiTomlNames()
    {
        Hosting(desktop: false);
        ReportHosting.Named(Services, Named(s_configured.Path), _place.Path);
        Services.GetRequiredService<ClusterSurfaces>()
            .WithConfigurationFiles([s_configured.Path], _place.Path);
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        IRenderedComponent<Reports> page = At(
            ScopeLink.Reports(report: quest.Name, parameter: quest.Parameter!.Choices[0]));

        Assert.NotNull(page.Find(".report-tally"));
        Assert.NotEmpty(page.FindAll(".report-rows a.report-row-name"));
    }

    [Fact]
    public void AWebHostWhoseGuiTomlNamesNoClusterFileRegistersNone()
    {
        ServiceCollection services = [];

        ReportHosting.Named(services, Named(null), _place.Path);

        Assert.Empty(services);
    }

    // A web host's gui.toml naming the cluster's file, or none, and the
    // node it opens on.
    private static IConfiguration Named(string? cluster)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [SliceDelivery.ClusterKey] = cluster,
                [SliceDelivery.NodeKey] = s_configured.WithRole("storage"),
            })
            .Build();
    }

    [Fact]
    public void AHostWithNoClusterConfigurationSaysWhereAReportIsOpened()
    {
        Hosting(desktop: false);
        ReportEntry quest = Probing(ReportCatalog.List(Audit));

        foreach (string address in (string[])
            [
                ScopeLink.Reports(report: quest.Name),
                ScopeLink.Reports(report: quest.Name, parameter: quest.Parameter!.Choices[0]),
            ])
        {
            IRenderedComponent<Reports> page = At(address);

            Assert.Equal(
                ReportDetail.Where(quest.Name), page.Find("p.report-where").TextContent.Trim());
            Assert.Equal(quest.Parameter!.Choices.Count, page.FindAll("a.report-choice").Count);
            Assert.Empty(page.FindAll(".report-tally"));
        }
    }

    [Fact]
    public void ARuntimeThatCarriesNoReportsIsSaidInItsWords()
    {
        // The phone: a remote build, which refuses section 25 in words.
        const string Refusal = "REFUSED: this runtime is a remote build, which has no Reports.";
        Hosting(desktop: false);
        Services.AddSingleton(new ReportHosting(RemoteBuild, null));

        IRenderedComponent<Reports> page = At("/reports");

        Assert.Equal(
            $"NATIVE — the Reports cannot be read here: {Refusal}",
            page.Find("p.subs-said").TextContent.Trim());
        Assert.Empty(Rows(page));

        static bool RemoteBuild(
            [NotNullWhen(true)] out RuntimeReports? reports,
            [NotNullWhen(false)] out string? refusal)
        {
            reports = null;
            refusal = Refusal;

            return false;
        }
    }

    [Fact]
    public void ARefusalIsSaidInWords()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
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
