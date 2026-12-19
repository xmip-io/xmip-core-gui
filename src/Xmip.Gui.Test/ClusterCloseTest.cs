using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>The selector closes any local view, including the last, without
/// stopping nodes.</summary>
public sealed class ClusterCloseTest : BunitContext
{
    [Fact]
    public async Task AllViewsStayUsableWhenTheLastConfigurationCloses()
    {
        using ClusterSurfaces surfaces = ClusterSurfaces.Over(new ScriptedSurface());
        foreach (string cluster in surfaces.Clusters.ToArray())
        {
            surfaces.Close(cluster);
        }

        surfaces.LoadConfiguration("[service]\nshort_name='Only'\n[nodes.RX1]\nroles='receiving'",
            "Only.xmip");
        Services.AddSingleton(surfaces);
        Services.AddSingleton(_ => new RoleContext(Role.Observer, null));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        IRenderedComponent<Cluster> monitor = Render<Cluster>();
        IRenderedComponent<Topology> topology = Render<Topology>();
        IRenderedComponent<Configuration> configuration = Render<Configuration>();
        await monitor.Find(".cluster-close").ClickAsync();
        foreach (string markup in new[] { monitor.Markup, topology.Markup, configuration.Markup })
        {
            Assert.Contains("No cluster configuration loaded", markup, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ClosingAnInactiveClusterKeepsTheActiveOneAndClosingLastIsSafe()
    {
        using ClusterSurfaces surfaces = ClusterSurfaces.Over(new ScriptedSurface());
        foreach (string cluster in surfaces.Clusters.ToArray())
        {
            surfaces.Close(cluster);
        }

        surfaces.LoadConfiguration("[service]\nshort_name='A'\n[nodes.RX1]\nroles='receiving'",
            "First.xmip");
        surfaces.LoadConfiguration("[service]\nshort_name='B'\n[nodes.RX1]\nroles='receiving'",
            "Second.xmip");
        Services.AddSingleton(surfaces);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/topology?cluster=A");
        IRenderedComponent<ClusterChooser> chooser = Render<ClusterChooser>(parameters =>
            parameters.Add(component => component.Cluster, "A"));
        Assert.Equal(2, chooser.FindAll(".cluster-close").Count);
        await chooser.Find("[aria-label='Close B']").ClickAsync();
        Assert.Equal(["A"], surfaces.Clusters);
        Assert.Contains("cluster=A", navigation.Uri, StringComparison.Ordinal);
        Assert.Single(chooser.FindAll(".cluster-close"));
        await chooser.Find("[aria-label='Close A']").ClickAsync();
        Assert.Empty(surfaces.Clusters);
        Assert.Empty(chooser.FindAll(".cluster-close"));
        Assert.Empty(surfaces.Showing(null));
        Assert.Contains("No cluster loaded", surfaces.First.Source, StringComparison.Ordinal);
    }
}
