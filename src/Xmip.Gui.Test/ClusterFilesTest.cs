using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Xmip.Gui.Hosting;
using Xmip.Gui.Pages;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>Read-only files, external editor handoff and automatic reload.</summary>
public sealed class ClusterFilesTest : BunitContext
{
    private static readonly TestCluster s_fixture = TestCluster.Read();

    [Fact]
    public async Task SaveAsHandsOnlyTheSelectedConfigurationToTheNativePicker()
    {
        using ClusterSurfaces session = ClusterSurfaces.Over(new ScriptedSurface());
        session.LoadConfiguration(s_fixture.ReceivingFile("A"), "First.xmip");
        string text = s_fixture.ReceivingFile("B");
        session.LoadConfiguration(text, "Second.xmip");
        List<(string, string)> saved = [];
        Services.AddSingleton(new ClusterFileTools(() => Task.FromResult<string?>(null),
            _ => Task.FromResult(false), SaveAs: (name, source) =>
            {
                saved.Add((name, source));
                return Task.CompletedTask;
            }));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/monitor?cluster=B");
        IRenderedComponent<Xmip.Gui.Components.SaveClusterAs> action =
            Render<Xmip.Gui.Components.SaveClusterAs>(parameters =>
            parameters.Add(component => component.Session, session));
        await action.Find("button").ClickAsync();
        Assert.Equal(("Second.xmip", text), Assert.Single(saved));
        Assert.Equal("Second.xmip", session.ConfigurationFile("B"));
    }

    [Theory]
    [InlineData("load")]
    [InlineData("open")]
    [InlineData("open-with")]
    public async Task LogoActionInvokesTheNativeToolOnceAndKeepsTheCluster(string action)
    {
        using TestFolder folder = new("file-menu-action");
        string path = folder.Inside("Source.xmip");
        await File.WriteAllTextAsync(path, s_fixture.ReceivingFile("Source"),
            Xunit.TestContext.Current.CancellationToken);
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Xmip:Surface"] = "snapshot",
                ["Xmip:Snapshot"] = folder.Inside("missing.xmip"),
                ["Xmip:ClusterConfiguration"] = path,
            }).Build();
        using IDisposable lifetime = (IDisposable)configuration;
        Services.AddSingleton(_ => SurfaceChoice.OpenAll(configuration, folder.Path));
        List<string> called = [];
        Services.AddSingleton(new ClusterFileTools(() =>
        {
            called.Add("load");
            return Task.FromResult<string?>(path);
        }, file =>
        {
            Assert.Equal(path, file);
            called.Add("open");
            return Task.FromResult(true);
        }, file =>
        {
            Assert.Equal(path, file);
            called.Add("open-with");
            return Task.FromResult(true);
        }));
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/cluster-files?cluster=Source&action={action}");
        IRenderedComponent<ClusterFiles> page = Render<ClusterFiles>();
        page.WaitForAssertion(() =>
        {
            Assert.Equal([action], called);
            Assert.Contains("cluster=Source", navigation.Uri, StringComparison.Ordinal);
            Assert.DoesNotContain("action=", navigation.Uri, StringComparison.Ordinal);
        });
        await DisposeComponentsAsync();
    }

    [Fact]
    public async Task PickedConfigurationOpensReadOnlyAndHandsTheSamePathToAssociatedApplication()
    {
        using TestFolder folder = new("cluster-files");
        string path = folder.Inside("Cluster #1.xmip");
        string text = s_fixture.ReceivingFile("T");
        await File.WriteAllTextAsync(path, text, Xunit.TestContext.Current.CancellationToken);
        string? handed = null;
        string? chosen = null;
        Services.AddSingleton(_ => ClusterSurfaces.Over(new ScriptedSurface()));
        Services.AddSingleton(new ClusterFileTools(() => Task.FromResult<string?>(path), file =>
        {
            handed = file;
            return Task.FromResult(true);
        }, file =>
        {
            chosen = file;
            return Task.FromResult(true);
        }));
        IRenderedComponent<ClusterFiles> page = Render<ClusterFiles>();
        await page.Find("button.open-cluster").ClickAsync(new());
        Assert.Contains("OK: opened Cluster #1.xmip; 1 nodes.", page.Find(".status").TextContent,
            StringComparison.Ordinal);
        Assert.Contains(s_fixture.Nodes[0], page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("input, textarea, select"));
        Assert.DoesNotContain(page.FindAll("button"),
            button => button.TextContent.Trim() == "Save");
        await page.Find("button.open-associated").ClickAsync(new());
        Assert.Equal(path, handed);
        await page.Find("button.open-with").ClickAsync(new());
        Assert.Equal(path, chosen);
        Assert.Equal(text, await File.ReadAllTextAsync(path,
            Xunit.TestContext.Current.CancellationToken));

        await File.AppendAllTextAsync(path, $"\n[nodes.{s_fixture.Nodes[2]}]\nroles='sending'\n",
            Xunit.TestContext.Current.CancellationToken);
        page.WaitForAssertion(() =>
            Assert.Contains(s_fixture.Nodes[2], page.Markup, StringComparison.Ordinal),
            TimeSpan.FromSeconds(5));
        string replacement = folder.Inside("atomic-save.tmp");
        await File.WriteAllTextAsync(replacement,
            text.Replace(s_fixture.Nodes[0], s_fixture.Nodes[1], StringComparison.Ordinal),
            Xunit.TestContext.Current.CancellationToken);
        File.Move(replacement, path, overwrite: true);
        page.WaitForAssertion(() =>
        {
            Assert.Contains(s_fixture.Nodes[1], page.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain(s_fixture.Nodes[2], page.Markup, StringComparison.Ordinal);
        }, TimeSpan.FromSeconds(5));
        await DisposeComponentsAsync();
    }

    [Fact]
    public async Task MissingFileDoesNotBecomeAnEmptyEditableCluster()
    {
        using TestFolder folder = new("cluster-files-missing");
        Services.AddSingleton(_ => ClusterSurfaces.Over(new ScriptedSurface()));
        Services.AddSingleton(new ClusterFileTools(
            () => Task.FromResult<string?>(folder.Inside("missing.xmip")),
            _ => Task.FromResult(false)));
        IRenderedComponent<ClusterFiles> page = Render<ClusterFiles>();
        await page.Find("button.open-cluster").ClickAsync(new());
        Assert.Contains("FAILED:", page.Find(".status").TextContent,
            StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".open-associated"));
        await DisposeComponentsAsync();
    }

    [Theory]
    [InlineData(Role.Observer, false)]
    [InlineData(Role.Operator, false)]
    [InlineData(Role.Developer, true)]
    [InlineData(Role.Administrator, true)]
    public void DownloadingAHostSourceKeepsItsConfigurationPermissionGate(Role role, bool allowed)
    {
        using TestFolder folder = new("source-download-rights");
        string path = folder.Inside("Source.xmip");
        File.WriteAllText(path, s_fixture.ReceivingFile("Source"));
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Xmip:Surface"] = "snapshot",
                ["Xmip:Snapshot"] = folder.Inside("no-publication.xmip"),
                ["Xmip:ClusterConfiguration"] = path,
            }).Build();
        using IDisposable lifetime = (IDisposable)configuration;
        Services.AddSingleton(_ => SurfaceChoice.OpenAll(configuration, folder.Path));
        Services.AddSingleton(_ => new RoleContext(role, RoleAssignment.ProcessCaller()));
        IRenderedComponent<ClusterFiles> page = Render<ClusterFiles>();
        Assert.Equal(allowed, page.FindAll("a[download]").Count == 1);
        Assert.Contains(s_fixture.Nodes[0], page.Markup, StringComparison.Ordinal);
        page.Dispose();
    }

    [Fact]
    public async Task EditorFailureIsShownWithoutBreakingTheConfigurationView()
    {
        using TestFolder folder = new("editor-failure");
        string path = folder.Inside("Cluster.xmip");
        await File.WriteAllTextAsync(
            path, s_fixture.ReceivingFile("E"),
            Xunit.TestContext.Current.CancellationToken);
        Services.AddSingleton(_ => ClusterSurfaces.Over(new ScriptedSurface()));
        Services.AddSingleton(new ClusterFileTools(() => Task.FromResult<string?>(path),
            _ => Task.FromResult(true),
            _ => Task.FromException<bool>(new IOException("Editor could not open this path"))));
        IRenderedComponent<ClusterFiles> page = Render<ClusterFiles>();
        await page.Find("button.open-cluster").ClickAsync(new());
        await page.Find("button.open-with").ClickAsync(new());
        Assert.Contains("FAILED: Editor could not open this path", page.Find(".status").TextContent,
            StringComparison.Ordinal);
        Assert.Contains(s_fixture.Nodes[0], page.Markup, StringComparison.Ordinal);
        Assert.NotEmpty(page.FindAll("button.open-cluster"));
        await DisposeComponentsAsync();
    }
}
