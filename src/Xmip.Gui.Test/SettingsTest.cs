using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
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
/// and Visualize Integration, moved there from the Topology (the owner:
/// <i>More actions shall go to settings. For example 'Pause Movement'</i>,
/// then <i>Under settings, the option Movement has to change, Visualize
/// Integration, On or Off</i>). Each is a row named with its tooltip, its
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
    public void VisualizeIntegrationIsChosenInSettingsAndOffThePulsesStand()
    {
        IRenderedComponent<Themed> page = Framed();
        Assert.DoesNotContain("paused", page.Find("div.topology-canvas").ClassList);

        IElement[] visualize = Open(page, Choices.VisualizeIntegration);
        Assert.Equal(["On", "Off"], visualize.Select(choice => choice.TextContent.Trim()));
        Assert.StartsWith(
            "What moved rides the Topology's lines as pulses",
            visualize[0].GetAttribute("title"),
            StringComparison.Ordinal);
        Assert.StartsWith(
            "The Topology's pulses stand along their lines",
            visualize[1].GetAttribute("title"),
            StringComparison.Ordinal);
        Assert.Equal(
            ["true", "false"], visualize.Select(choice => choice.GetAttribute("aria-pressed")));
        Assert.Empty(visualize.SelectMany(choice => choice.QuerySelectorAll(".settings-swatch")));

        visualize[1].Click();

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
    }

    [Fact]
    public void AValueKeptUnderTheOldMovementKeyIsNotRead()
    {
        File.WriteAllText(
            _folder.Inside(PreferenceFile.Name), "[movement]\nchoice = \"paused\"\n");

        Assert.Equal(VisualizeIntegration.On, _store.Chosen(Choices.VisualizeIntegration));
    }

    [Fact]
    public void TheChoicesComeFirstInTheirOrderThenTheViewsThenManage()
    {
        IRenderedComponent<Themed> page = Framed();
        page.Find("button.settings-cog").Click();

        IElement[] names = [.. page.FindAll(".settings-panel .settings-name")];
        Assert.Equal(
            ["Theme", "Accent Color", "Visualize Integration", "Views", "Manage"],
            names.Select(name => name.TextContent));
        Assert.Equal(
            [.. Choices.All.Select(choice => choice.Said)],
            names.Take(Choices.All.Count).Select(name => name.GetAttribute("title")));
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
    private static IElement[] Open(IRenderedComponent<Themed> page, IChoice choice)
    {
        if (page.FindAll(".settings-panel").Count == 0)
        {
            page.Find("button.settings-cog").Click();
        }

        return
        [
            .. page.FindAll(
                $".settings-panel [aria-labelledby='settings-{choice.Key}'] .settings-choice"),
        ];
    }
}
