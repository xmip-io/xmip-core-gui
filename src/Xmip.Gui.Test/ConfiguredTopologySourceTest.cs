using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Any selected cluster file supplies its map before a single node connects.</summary>
public sealed class ConfiguredTopologySourceTest
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public void EndingATestClearsTheLastFaultAndRatesUntilTheNextRun()
    {
        using TestFolder folder = new("ended-run");
        string file = folder.Inside("cluster.xmip");
        string path = folder.Inside("snapshot.xmip");
        string root = s_fixture.Scope;
        string first = s_fixture.Nodes[0];
        string second = s_fixture.Nodes[1];
        File.WriteAllText(file, $"[service]\ncluster_name='{s_fixture.Name}'\n"
            + $"[nodes.{first}]\nroles='storage'\n[nodes.{second}]\nroles='receiving'\n"
            + $"[storage]\nnodes=['{first}:7443']\n");
        ConfiguredTopology map = new();
        TopologySnapshot Read(bool ended)
        {
            string text = $"source='test'\nnode='{root}'\n"
                + $"[[records]]\nscope='{root}/node/{second}'\nstate='done'\n"
                + (ended ? $"[[records]]\nscope='{root}/test/ended'\nstate='paused'\n" : "")
                + $"[[topology.nodes]]\nid='node/{second}'\nstate='done'\n";
            File.WriteAllText(path, text);
            using SnapshotOperator surface = new(path);
            return map.Read(file, surface, surface.Topology());
        }

        TopologySnapshot live = Read(false);
        Assert.False(map.TestEnded);
        Assert.Contains(live.Nodes, node => node.State == HealthState.Done);
        TopologySnapshot stopped = Read(true);
        Assert.True(map.TestEnded);
        Assert.True(map.IsStale);
        Assert.NotEmpty(stopped.Links);
        Assert.Equal(live.Links.Select(link => link.Id), stopped.Links.Select(link => link.Id));
        Assert.All(stopped.Nodes, node => Assert.Equal(HealthState.Paused, node.State));
        Assert.All(stopped.Links, link =>
        {
            Assert.Equal(HealthState.Paused, link.State);
            Assert.False(link.HasJourneyRate || link.HasStreamRate);
            Assert.Null(link.PayloadRate);
            Assert.Equal(0d, link.Rate);
        });
        Assert.Contains(Read(false).Nodes, node => node.State == HealthState.Done);
        Assert.False(map.TestEnded);
    }

    [Fact]
    public void EveryShippedClusterDesignDrawsItsOwnDeclaredNodesWithoutLivePublications()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName,
            "architecture.toml")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        string folder = Path.Combine(directory.FullName, "test", "core", "system-test",
            "configuration");
        string[] files = Directory.GetFiles(folder, "*.xmip");
        Assert.True(files.Length >= 3);
        foreach (string file in files)
        {
            Assert.True(ConfigurationViews.TryRead(File.ReadAllText(file),
                out ConfigurationViews views, out string refusal), refusal);
            ConfiguredTopology map = new();
            ScriptedSurface offline = new() { IsAvailable = false };
            TopologySnapshot shown = map.Read(file, offline, TopologySnapshot.Empty("offline"));
            Assert.Empty(map.Refusal);
            Assert.Equal(views.Of("node")!.Entries.Count,
                shown.Nodes.Count(node => node.Kind == TopologyNodeKind.Node));
            Assert.NotEmpty(shown.Links);
            Assert.True(map.IsStale);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(17)]
    public void TheNativeMapAcceptsArbitraryNamesAndNodeCounts(int count)
    {
        string text = "[service]\ncluster_name = \"arbitrary-design\"\nshort_name = \"Any\"\n"
            + string.Concat(Enumerable.Range(0, count).Select(number =>
                $"[nodes.\"machine-{number * 7}\"]\nroles = \"receiving\"\n"));
        RuntimeDesign design = RuntimeLibrary.Section(
            static rules => rules.Design, RuntimeDesign.Entrypoints);
        Assert.True(design.TryTopology(text, "arbitrary.xmip", out string? publication,
            out string? refusal), refusal);
        Assert.True(RuntimeLibrary.Rules.Publications.TryRead(publication,
            out Publication? read, out refusal), refusal);
        Assert.NotNull(read.Topology);
        Assert.Equal(count, read.Topology.Nodes.Count(node => node.Kind == TopologyNodeKind.Node));
        Assert.Empty(read.Topology.Links);
    }

    [Fact]
    public void LiveStorageFailoverUpdatesCachedAccessWithoutChangingTheFile()
    {
        using TestFolder folder = new("storage-projection");
        string file = folder.Inside("Example.xmip");
        string first = s_fixture.Nodes[0];
        string second = s_fixture.Nodes[1];
        File.WriteAllText(file, $"[service]\ncluster_name='{s_fixture.Name}'\n"
            + $"[nodes.{first}]\nroles='storage'\n[nodes.{second}]\nroles='storage'\n"
            + $"[nodes.{s_fixture.Nodes[2]}]\nroles='receiving'\n"
            + $"[storage]\nnodes=['{first}:7443','{second}:7443']\n");
        ConfiguredTopology map = new();
        TopologySnapshot Read(bool switched)
        {
            string text = $"source='live'\nnode='{s_fixture.Scope}'\n"
                + $"[[topology.nodes]]\nid='node/{first}'\nstanding='"
                + (switched ? "standby" : "primary") + "'\n"
                + $"[[topology.nodes]]\nid='node/{second}'\nstanding='"
                + (switched ? "primary" : "standby") + "'\n";
            Assert.True(RuntimeLibrary.Rules.Publications.TryRead(text,
                out Publication? read, out string? refusal), refusal);
            Assert.NotNull(read.Topology);
            return map.Read(file, new ScriptedSurface { Publication = text }, read.Topology);
        }

        TopologySnapshot before = Read(false);
        TopologySnapshot after = Read(true);
        Assert.Empty(map.Refusal);
        Assert.Equal(before.Nodes.Select(node => node.Id), after.Nodes.Select(node => node.Id));
        Assert.All(after.Links.Where(link => link.Relation == TopologyRelation.WritesInto),
            link => Assert.Equal($"node/{second}", link.To));
        CommunicationLink copied = Assert.Single(after.Links,
            link => link.Relation == TopologyRelation.CopiesTo);
        Assert.Equal($"node/{second}", copied.From);
        Assert.Equal($"node/{first}", copied.To);
    }
}
