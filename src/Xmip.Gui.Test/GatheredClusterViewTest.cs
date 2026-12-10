using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// One host, one surface per cluster, each of its own kind (the design
/// approved 2026-11-12, sections 3.4 and 3.5): the test cluster local at a
/// node that gathers its view, and the second cluster a snapshot. The
/// chooser names both, and the status bar says where the records in view come
/// from: for the gathered one, after where the node is reached, what its view
/// says of itself — who gathered it and how many nodes it reached, in the
/// node's own words, never composed here. Web and Desktop render these
/// components.
/// </summary>
public sealed class GatheredClusterViewTest : BunitContext
{
    private static readonly TestCluster s_names = TestCluster.Read();

    private static readonly string s_words =
        $"{s_names.Name}, gathered by a monitoring node: 3 of 3 nodes reached";

    public GatheredClusterViewTest()
    {
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
    }

    [Fact]
    public void TheChooserNamesEachClusterAndTheStatusBarSaysWhoGatheredTheOneInView()
    {
        RuntimeSecurityRoles roles = RuntimeLibrary.Rules.SecurityRoles;
        Assert.True(roles.TryProcess(out HeldCaller? held, out string? refused), refused);
        using HeldCaller me = held;
        Assert.True(
            RuntimeLibrary.Rules.Remotes.TryServeLocal(
                TestEndpoint.Named("gathered-view"), [me.Name], [], [], "gathered-view",
                out ServedNode? serving, out string? reason),
            reason);
        using ServedNode served = serving;
        served.Post(File.ReadAllText(Fixture("snapshot.xmip")));
        served.PostCluster(Gathered());

#pragma warning disable CA2000 // ClusterSurfaces disposes the operators it is given.
        using ClusterSurfaces surfaces = ClusterSurfaces.Over(
            [new LocalOperator(served.Address), new SnapshotOperator(Fixture("cluster-cl2.xmip"))]);
#pragma warning restore CA2000
        string second = surfaces.Clusters[1];
        Services.AddSingleton(surfaces);

        IRenderedComponent<Cluster> gathered = Render<Cluster>();

        Assert.Equal(
            [s_names.Name, second],
            gathered.FindAll("a.cluster-pick").Select(pick => pick.TextContent.Trim()));
        Assert.Equal(
            $"LOCAL — {served.Address} — {s_words}",
            Render<StatusBar>().Find(".status-source").TextContent.Trim());

        Services.GetRequiredService<NavigationManager>()
            .NavigateTo($"/?{ClusterView.Query}={second}");

        Assert.StartsWith(
            "SNAPSHOT — ", Render<StatusBar>().Find(".status-source").TextContent.Trim(),
            StringComparison.Ordinal);
    }

    private static string Fixture(string name)
    {
        return Path.Combine(AppContext.BaseDirectory, "Fixture", name);
    }

    // The cluster fixture as a gathered view, saying the words of itself.
    private static string Gathered()
    {
        string[] lines = File.ReadAllText(Fixture("cluster.xmip")).Split('\n');
        int said = Array.FindIndex(
            lines, line => line.StartsWith("source = ", StringComparison.Ordinal));
        lines[said] = $"source = \"{s_words}\"";
        return string.Join('\n', lines);
    }
}
