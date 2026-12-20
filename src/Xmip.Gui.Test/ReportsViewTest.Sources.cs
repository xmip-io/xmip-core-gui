using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

public sealed partial class ReportsViewTest
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public void ReportsUseTheSelectedFileAndDoNotInheritAnotherClustersDefaultNode()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ClusterSurfaces surfaces = Services.GetRequiredService<ClusterSurfaces>();
        string path = Path.Combine(Path.GetDirectoryName(s_configured.Path)!,
            "Maximum Recommended Environment.xmip");
        ClusterConfiguration configuration = ClusterConfiguration.Open(path);
        surfaces.LoadConfiguration(configuration.Text, Path.GetFileName(path), path);
        ReportEntry entry = ReportCatalog.Named(Audit, "Parties").Entries[0];

        IRenderedComponent<Reports> unselected = At(
            ScopeLink.Reports(new(configuration.Name), entry.Name));
        Assert.Contains("name one of", unselected.Find(".subs-said.refused").TextContent,
            StringComparison.Ordinal);
        Assert.Equal(configuration.Nodes,
            unselected.FindAll(".report-nodes a").Select(link => link.TextContent.Trim()));
        unselected.Dispose();

        string node = configuration.Nodes[^1];
        ReportProbed expected = ReportCatalog.Open(new(entry.Name, path) { Node = node }, Audit);
        IRenderedComponent<Reports> opened = At(
            ScopeLink.Reports(new(configuration.Name), entry.Name, node: node));
        Assert.Equal(expected.Rows.Select(row => row.Name),
            opened.FindAll(".report-row-name").Select(link => link.TextContent.Trim()));
    }

    [Fact]
    public void UploadedAndClosedConfigurationsNeverUseTheHostsDefaultReportFile()
    {
        Hosting(desktop: true, node: s_configured.WithRole("storage"));
        ClusterSurfaces surfaces = Services.GetRequiredService<ClusterSurfaces>();
        surfaces.LoadConfiguration("[service]\nshort_name='Uploaded'\n"
            + $"[nodes.{s_fixture.Nodes[0]}]\nroles='receiving'", "Uploaded.xmip");
        IRenderedComponent<Reports> uploaded = At(
            ScopeLink.Reports(new("Uploaded"), "Parties"));
        Assert.Empty(uploaded.FindAll(".report-tally"));
        Assert.Empty(uploaded.FindAll(".report-nodes a"));
        Assert.NotEmpty(uploaded.FindAll(".report-where"));

        foreach (string cluster in surfaces.Clusters.ToArray())
        {
            surfaces.Close(cluster);
        }

        IRenderedComponent<Reports> closed = At(ScopeLink.Reports(report: "Parties"));
        Assert.Empty(closed.FindAll(".report-tally"));
        Assert.Empty(closed.FindAll(".report-nodes a"));
    }
}
