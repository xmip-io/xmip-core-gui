using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Components;
using Xmip.Gui.Hosting;
using Xmip.Gui.Pages;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The operator's choices in Settings beside the theme (ADR-0052, amendment
/// 2026-12-08): the accent color of whatever is chosen, active or primary
/// (the owner: <i>Under settings one should be able to select color, the
/// logo shall always be green but the rest should be configurable</i>, and
/// <i>The Settings headline Color has to be changed to Accent Color</i>),
/// with Visualize Integration on the main bar (2026-12-16). Each appearance
/// choice is a row named with its tooltip, its
/// choices each with theirs and the one in force pressed, kept by the
/// host's store and painted on the frame every host draws in; the logo
/// stays the brand's green whatever is chosen
/// (<see cref="AccentStylesheetTest"/>).
/// </summary>
public sealed class SettingsTest : BunitContext
{
    private readonly TestFolder _folder = new("settings");

    private readonly PreferenceFile _store;

    public SettingsTest()
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixture", "cluster.xmip");
        _store = new PreferenceFile(_folder.Inside(PreferenceFile.Name));
        Services.AddSingleton<IPreferenceStore>(_store);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton(_ => ClusterSurfaces.Over(new SnapshotOperator(fixture)));
        Services.AddSingleton(_ => new RoleContext(Role.Observer, RoleAssignment.ProcessCaller()));
        Services.AddSingleton(new ProgramAudit("Xmip.Gui.Test", Unacted.Audit));
    }

    [Fact]
    public void AColorIsChosenInSettingsAndTheLogoStaysTheBrandsGreen()
    {
        IRenderedComponent<Themed> page = Framed();
        IElement logo = page.Find("nav.topnav img.logo");
        string? source = logo.GetAttribute("src");
        Assert.Equal("_content/Xmip.Gui/xmip-logo.png", source);
        Assert.Equal("green", page.Find(".themed").GetAttribute("data-accent"));

        // Each color by its name, shown in its own color, with its tooltip.
        IElement[] colors = Open(page, Choices.Accent);
        Assert.Equal(
            Choices.Accent.Offers.Select(offer => offer.Name),
            colors.Select(color => color.TextContent.Trim()));
        Assert.Equal(
            Choices.Accent.Offers.Select(offer => offer.Word),
            colors.Select(color =>
                color.QuerySelector(".settings-swatch")?.GetAttribute("data-accent")));
        Assert.All(colors, color =>
            Assert.False(string.IsNullOrEmpty(color.GetAttribute("title")), "a tooltip"));
        Assert.Equal("true", colors[0].GetAttribute("aria-pressed"));

        foreach (Offered offer in Choices.Accent.Offers.Skip(1))
        {
            Open(page, Choices.Accent)
                .Single(color => color.TextContent.Trim() == offer.Name)
                .Click();

            page.WaitForAssertion(() =>
                Assert.Equal(offer.Word, page.Find(".themed").GetAttribute("data-accent")));
            logo = page.Find("nav.topnav img.logo");
            Assert.Equal(source, logo.GetAttribute("src"));
            Assert.Equal("logo", logo.ClassName);
            Assert.Null(logo.GetAttribute("style"));
            Assert.Null(logo.GetAttribute("data-accent"));
        }

        Assert.Equal(Accent.Yellow, _store.Chosen(Choices.Accent));
        Assert.Equal(
            ["false", "false", "false", "false", "false", "false", "false", "true"],
            Open(page, Choices.Accent).Select(color => color.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void SettingsOfferTheOwnersColorsAndSayMonochromeTurnsWithTheTheme()
    {
        // The owner, 2026-12-08: *The accent colors offered are too few,
        // Black on White (inverts depending on Dark Mode or not, call it
        // monochrome), blue, brown, yellow.*
        Assert.Equal(
            ["Green", "Monochrome", "Blue", "Teal", "Violet", "Pink", "Brown", "Yellow"],
            Choices.Accent.Offers.Select(offer => offer.Name));
        Assert.Equal(Accent.Green, Choices.Accent.Default);

        IElement monochrome = Open(Framed(), Choices.Accent)
            .Single(color => color.TextContent.Trim() == "Monochrome");
        string? said = monochrome.GetAttribute("title");
        Assert.StartsWith("Black on white in the light theme", said, StringComparison.Ordinal);
        Assert.Contains("white on black in the dark", said, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReplacingALoadedFileRefreshesTheSessionWhileTheMonitorIsOpen()
    {
        ClusterSurfaces surfaces = Services.GetRequiredService<ClusterSurfaces>();
        foreach (string name in surfaces.Clusters)
        {
            surfaces.Close(name);
        }

        TestCluster fixture = TestCluster.Read();
        string text = fixture.ReceivingFile("Sample");
        string path = _folder.Inside("Sample.xmip");
        CancellationToken token = Xunit.TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(path, text, token);
        surfaces.LoadConfiguration(text, "Sample.xmip", path);
        IRenderedComponent<Frame> frame = Render<Frame>(parameters =>
            parameters.AddChildContent<Cluster>());
        string replacement = _folder.Inside("saved.tmp");
        string updated = fixture.ReceivingFile("Updated");
        await File.WriteAllTextAsync(replacement, updated, token);
        File.Move(replacement, path, overwrite: true);
        frame.WaitForAssertion(() =>
        {
            Assert.Equal(["Updated"], surfaces.Clusters);
            Assert.Equal(updated, surfaces.ConfigurationText("Updated"));
            Assert.Single(frame.FindAll("[aria-label='Close Updated']"));
        }, TimeSpan.FromSeconds(5));

        JSInterop.Mode = JSRuntimeMode.Loose;
        await frame.Find(".cluster-close").ClickAsync();
        surfaces.RefreshConfiguration("Updated", path);
        Assert.Empty(surfaces.Clusters);
    }

    [Fact]
    public async Task RecentTabsWaitForAClickAndOpenTheCurrentFile()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        string path = _folder.Inside("Previous.xmip");
        Services.AddSingleton(new RecentFiles(() => Task.FromResult<string?>(path),
            _ => Task.CompletedTask));
        Services.AddSingleton(new ClusterFileTools(() => Task.FromResult<string?>(null),
            _ => Task.FromResult(false)));
        ClusterSurfaces surfaces = Services.GetRequiredService<ClusterSurfaces>();
        surfaces.Close(surfaces.Showing(null));
        IRenderedComponent<Frame> frame = Render<Frame>(parameters =>
            parameters.AddChildContent<Topology>());
        Assert.Empty(surfaces.Clusters);
        Assert.Empty(frame.FindAll(".visualize-button, footer"));
        await File.WriteAllTextAsync(path, TestCluster.Read().ReceivingFile("Current"),
            Xunit.TestContext.Current.CancellationToken);
        await frame.Find("[aria-label='Recent clusters'] button").ClickAsync();
        Assert.Equal(["Current"], surfaces.Clusters);
        Assert.Empty(frame.FindAll("[aria-label='Recent clusters']"));
        await frame.Find(".cluster-close").ClickAsync();
        Assert.Empty(surfaces.Clusters);
        Assert.Single(frame.FindAll("[aria-label='Recent clusters'] button"));
        await frame.Find(".themed").KeyDownAsync(
            new KeyboardEventArgs { CtrlKey = true, Key = "z" });
        Assert.Equal(["Current"], surfaces.Clusters);
        await frame.Find(".themed").KeyDownAsync(
            new KeyboardEventArgs { CtrlKey = true, Key = "y" });
        Assert.Empty(surfaces.Clusters);
    }

    [Fact]
    public async Task EmptySessionOffersOnlyLoadAndReturnsToItAfterTheLastClose()
    {
        ClusterSurfaces surfaces = Services.GetRequiredService<ClusterSurfaces>();
        foreach (string name in surfaces.Clusters)
        {
            surfaces.Close(name);
        }

        JSInterop.Mode = JSRuntimeMode.Loose;
        IRenderedComponent<Frame> frame = Render<Frame>(parameters =>
            parameters.AddChildContent<Topology>());
        await AssertEmpty();
        string text = TestCluster.Read().ReceivingFile("Sample");
        frame.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>()
            .UploadFiles(InputFileContent.CreateFromText(text, "Example.xmip"));
        Assert.Single(frame.FindAll(".cluster-close"));
        Assert.Single(frame.FindAll(".visualize-button"));
        await frame.Find("[data-menu='xmip'] > button").ClickAsync();
        IElement save = frame.Find("#navigation-xmip a[download]");
        Assert.Equal("Example.xmip", save.GetAttribute("download"));
        Assert.Equal("data:application/octet-stream;base64,"
            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text)),
            save.GetAttribute("href"));
        await frame.Find(".cluster-close").ClickAsync();
        await AssertEmpty();

        async Task AssertEmpty()
        {
            Assert.Empty(frame.FindAll(".topnav-views, .topology-canvas, footer, input"));
            await frame.Find("[data-menu='xmip'] > button").ClickAsync();
            Assert.Single(frame.FindAll("#navigation-xmip input[type=file]"));
            Assert.Empty(frame.FindAll("a[download], .visualize-button"));
        }
    }

    [Fact]
    public void TheMainBarsVisualizationButtonKeepsTheChoiceAndStopsAndRestartsMovement()
    {
        IRenderedComponent<Themed> page = Framed();
        Assert.DoesNotContain("paused", page.Find("div.topology-canvas").ClassList);

        IElement visualize = page.Find("nav.topnav button.visualize-button");
        Assert.Empty(visualize.TextContent.Trim());
        Assert.Equal("Visualize Integration: On", visualize.GetAttribute("aria-label"));
        Assert.StartsWith("Visualize Integration: On.", visualize.GetAttribute("title"),
            StringComparison.Ordinal);
        Assert.Equal("true", visualize.GetAttribute("aria-pressed"));
        Assert.Contains("all views", visualize.GetAttribute("title"), StringComparison.Ordinal);
        visualize.Click();

        // At once, on the Desktop as on the Web: the frame hands the choice
        // down to the view that moves, and its pulses stand still.
        page.WaitForAssertion(() =>
            Assert.Contains("paused", page.Find("div.topology-canvas").ClassList));
        Assert.Empty(page.FindAll("animateMotion"));
        Assert.Equal(
            "off", page.Find(".themed").GetAttribute("data-visualize-integration"));
        Assert.Null(page.Find(".themed").GetAttribute("data-movement"));
        Assert.Equal(VisualizeIntegration.Off, _store.Chosen(Choices.VisualizeIntegration));
        string kept = File.ReadAllText(_folder.Inside(PreferenceFile.Name));
        Assert.Contains("[visualize-integration]", kept, StringComparison.Ordinal);
        Assert.DoesNotContain("[movement]", kept, StringComparison.Ordinal);
        Assert.Equal("Visualize Integration: Off",
            page.Find("button.visualize-button").GetAttribute("aria-label"));
        Assert.StartsWith("Visualize Integration: Off.",
            page.Find("button.visualize-button").GetAttribute("title"), StringComparison.Ordinal);
        Assert.Equal("false", page.Find("button.visualize-button").GetAttribute("aria-pressed"));
        IRenderedComponent<Themed> monitor = Render<Themed>(parameters => parameters
            .AddChildContent<TopNav>().AddChildContent<Cluster>());
        Assert.Equal("off", monitor.Find(".themed").GetAttribute("data-visualize-integration"));
        Assert.Equal("Visualize Integration: Off",
            monitor.Find("button.visualize-button").GetAttribute("aria-label"));
        Assert.NotEmpty(monitor.FindAll(".stages .stage"));

        page.Find("button.visualize-button").Click();

        page.WaitForAssertion(() =>
            Assert.DoesNotContain("paused", page.Find("div.topology-canvas").ClassList));
        Assert.Equal(VisualizeIntegration.On, _store.Chosen(Choices.VisualizeIntegration));
        monitor.WaitForAssertion(() =>
            Assert.Equal("on", monitor.Find(".themed").GetAttribute("data-visualize-integration")));
    }

    [Fact]
    public void AValueKeptUnderTheOldMovementKeyIsNotRead()
    {
        File.WriteAllText(
            _folder.Inside(PreferenceFile.Name), "[movement]\nchoice = \"paused\"\n");

        Assert.Equal(VisualizeIntegration.On, _store.Chosen(Choices.VisualizeIntegration));
    }

    [Fact]
    public void SettingsContainsPersonalChoicesAndNavigationPreferences()
    {
        IRenderedComponent<Themed> page = Framed();
        page.Find("button.me-button").Click();

        IElement[] names = [.. page.FindAll(".settings-panel .settings-name")];
        Assert.Equal(
            ["Theme", "Accent Color", "Navigation"],
            names.Select(name => name.TextContent));
        Assert.Equal(
            [.. Choices.Settings.Select(choice => choice.Said)],
            names.Take(Choices.Settings.Count).Select(name => name.GetAttribute("title")));
        Assert.All(names, name =>
            Assert.False(string.IsNullOrEmpty(name.GetAttribute("title")), "a tooltip"));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _folder.Dispose();
    }

    // The bar in the frame, and beneath it the view that moves.
    private IRenderedComponent<Themed> Framed()
    {
        return Render<Themed>(parameters => parameters
            .AddChildContent<TopNav>()
            .AddChildContent<Topology>());
    }

    // The choices of `choice`'s row, the panel opened where it is closed.
    private static IElement[] Open(IRenderedComponent<Themed> page, Choice<Accent> choice)
    {
        if (page.FindAll(".settings-panel").Count == 0)
        {
            page.Find("button.me-button").Click();
        }

        return
        [
            .. page.FindAll(
                $".settings-panel [aria-labelledby='settings-{choice.Key}'] .settings-choice"),
        ];
    }
}
