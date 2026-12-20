using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>The native badge follows the selected cluster's actual Monitor evidence.</summary>
public sealed class MonitorIndicatorTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public void ChangesFollowTheSelectedClusterWithoutOpeningMonitor()
    {
        using TestFolder folder = new("monitor-indicator");
        string first = folder.Inside("first.xmip");
        string second = folder.Inside("second.xmip");
        Write(first, "first", "fine");
        Write(second, "second", "done");
#pragma warning disable CA2000 // The registered ClusterSurfaces owns both operators.
        Services.AddSingleton(_ => ClusterSurfaces.Over(
            [new SnapshotOperator(first), new SnapshotOperator(second)]));
#pragma warning restore CA2000
        MonitorIndicator? seen = null;
        IRenderedComponent<MonitorIndicatorView> view = Render<MonitorIndicatorView>(parameters =>
            parameters.Add(component => component.Changed, reading => seen = reading));
        Assert.Equal(new("first", "fine", "green"), seen);
        Assert.Empty(view.Markup);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/topology?cluster=second");
        view.WaitForAssertion(() => Assert.Equal(new("second", "done", "red"), seen));
        Write(second, "second", "stressed");
        view.WaitForAssertion(() => Assert.Equal(new("second", "stressed", "yellow"), seen),
            TimeSpan.FromSeconds(5));
        Write(first, "first", "done");
        Assert.Equal("second", seen?.Cluster);
    }

    [Fact]
    public void MissingHealthNeverReportsHealthy()
    {
        using TestFolder folder = new("monitor-indicator-empty");
        using SnapshotOperator surface = new(folder.Inside("missing.xmip"));
        Assert.Equal(new("empty", "no health recorded", "none"),
            MonitorIndicator.Read(surface, "empty"));
    }

    private static void Write(string path, string cluster, string mood) =>
        File.WriteAllText(path, $$"""
            node = "xmip:///{{cluster}}"

            [[records]]
            scope = "xmip:///{{cluster}}/node/{{s_fixture.Nodes[0]}}/ReceiveLocation/tcp"
            state = "{{mood}}"
            severity = 0
            evidence = "indicator test"
            observed_unix_nanos = 1789111688000000000
            """);
}
