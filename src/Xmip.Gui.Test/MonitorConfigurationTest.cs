using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Missing live publications do not erase the selected file's inventory.</summary>
public sealed class MonitorConfigurationTest : BunitContext
{
    [Fact]
    public void OfflineNodesRemainConfiguredAndOperationOnlyNodesStayHidden()
    {
        using TestFolder folder = new("monitor-configuration");
        string file = folder.Inside("Arbitrary cluster.xmip");
        File.WriteAllText(file, """
            [service]
            cluster_name = "inventory"
            short_name = "Inv"
            [nodes.console]
            roles = "operational+monitoring"
            [nodes.ingress]
            roles = "receiving"
            [nodes.processor]
            roles = "work-processing"
            [nodes.egress]
            roles = "sending"
            """);
        ScriptedSurface surface = new() { IsAvailable = false };
        Services.AddSingleton(_ => ClusterSurfaces.Over(surface)
            .WithConfigurationFiles([file], folder.Path));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        IRenderedComponent<Cluster> page = Render<Cluster>();

        Assert.Contains("3 node(s)", page.Find("section.cluster .detail").TextContent);
        Assert.Equal(["egress", "ingress", "processor"], page.FindAll("section.nodes a.scope")
            .Select(link => link.TextContent.Trim()).Order(StringComparer.Ordinal));
        Assert.DoesNotContain("console", page.Find("section.nodes").TextContent);
        Assert.All(page.FindAll("section.stages .items"), item =>
            Assert.Equal("none configured", item.TextContent.Trim()));

        surface.IsAvailable = true;
        page.Render();
        Assert.Contains("3 node(s)", page.Find("section.cluster .detail").TextContent);
    }

    [Fact]
    public void MissingPublicationsDoNotEraseConfiguredArtifactCounts()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName,
            "architecture.toml")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        string file = Directory.GetFiles(Path.Combine(directory.FullName, "test", "core",
            "system-test", "configuration"), "*.xmip").First();
        Assert.True(ConfigurationViews.TryRead(File.ReadAllText(file),
            out ConfigurationViews views, out string refusal), refusal);
        ScriptedSurface surface = new() { IsAvailable = false };
        Services.AddSingleton(_ => ClusterSurfaces.Over(surface)
            .WithConfigurationFiles([file], directory.FullName));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        IRenderedComponent<Cluster> page = Render<Cluster>();
        string[] kinds = ["receive-location", "work-process", "send-port"];
        for (int position = 0; position < kinds.Length; position++)
        {
            ArtifactView inventory = views.Of(kinds[position])!;
            Assert.NotEmpty(inventory.Entries);
            Assert.StartsWith($"{inventory.Title} ×{inventory.Entries.Count} · ",
                page.FindAll("section.stages .items")[position].TextContent.Trim(),
                StringComparison.Ordinal);
        }
    }
}
