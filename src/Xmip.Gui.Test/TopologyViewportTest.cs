using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Reading the map never requires accepting tiny labels: zoom and
/// fit change the drawing, while details are opened separately.</summary>
public sealed class TopologyViewportTest : BunitContext
{
    public TopologyViewportTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
    }

    [Theory]
    [InlineData("Zoom in", "zoom-125")]
    [InlineData("Zoom out", "zoom-75")]
    public void TheOperatorCanChangeTheDrawingSize(string action, string size)
    {
        IRenderedComponent<Topology> page = Render<Topology>();

        page.Find($"button[aria-label='{action}']").Click();

        Assert.Contains(size, page.Find(".topology-viewport").ClassList);
        Assert.Equal("false", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void FittingTheMapIsAnExplicitChoice()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        Assert.Contains("zoom-100", page.Find(".topology-viewport").ClassList);

        page.Find("button[title='Fit the whole diagram into the canvas']").Click();

        Assert.Contains("zoom-0", page.Find(".topology-viewport").ClassList);
    }

    [Fact]
    public void DetailsCanBeClosedWithoutChangingTheDrawingSize()
    {
        IRenderedComponent<Topology> page = Render<Topology>();
        page.Find(".topology-details-toggle").Click();
        Assert.Equal("true", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));

        page.Find(".topology-details-toggle").Click();

        Assert.Equal("false", page.Find(".topology-details-toggle").GetAttribute("aria-expanded"));
        Assert.Contains("zoom-100", page.Find(".topology-viewport").ClassList);
    }
}
