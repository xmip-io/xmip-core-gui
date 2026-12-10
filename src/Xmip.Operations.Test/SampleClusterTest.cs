namespace Xmip.Operations.Test;

/// <summary>
/// The sample cluster this repository ships, <c>samples/cluster.xmip</c> — the
/// file the desktop's <c>gui.toml</c> names — opens as a cluster and
/// validates in the runtime this estate built. The editing itself is
/// <c>Xmip.Surface</c>'s and proved in <c>Xmip.Surface.Test</c>.
/// </summary>
public sealed class SampleClusterTest
{
    [Fact]
    public void TheSampleOpensAsAClusterAndValidatesInTheRuntime()
    {
        // The estate's root, the directory holding architecture.toml, found by
        // the one rule every .NET host and test finds it by.
        string sample = Path.Combine(
            TomlDocument.BasePath(AppContext.BaseDirectory),
            "module", "core", "operation", "gui", "samples", "cluster.xmip");
        ClusterConfiguration cluster = ClusterConfiguration.Open(sample);

        Assert.True(cluster.Editable, cluster.Refusal);
        Assert.True(cluster.Views.IsCluster);
        Assert.NotEmpty(cluster.Nodes);

        using ConfigurationRuntime runtime = new(Estate.Library());
        ConfigurationVerdict verdict = runtime.Validate(cluster.Path, cluster.Text);
        Assert.True(verdict.Ok, verdict.Said);
    }
}
