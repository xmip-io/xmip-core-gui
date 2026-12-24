using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// One navigation for both hosts: frequent views directly on the bar, personal settings apart
/// from administration, the operator's ordering kept, and disclosure panels
/// that work by keyboard and never overlap each other (ADR-0052, 2026-12-14).
/// </summary>
public sealed partial class TopNavTest : BunitContext
{
    // The attribute bUnit marks a referenced element with.
    private const string Reference = "blazor:elementreference";

    // The theme's row's choices in the Settings panel; the views' row follows.
    private const string ThemeChoices =
        ".settings-panel [aria-labelledby='settings-theme'] .settings-choice";

    // A link a host adds, as the Desktop adds its own.
    private static readonly IReadOnlyList<string> s_configure = ["configure", "parties"];

    // Made here; the store's own folder beneath it is the store's to make.
    private readonly TestFolder _folder = new("bar");

    private readonly PreferenceFile _store;

    public TopNavTest()
    {
        Services.AddSingleton(_ => ClusterSurfaces.Over(new ScriptedSurface()));
        _store = new PreferenceFile(Kept);
        Services.AddSingleton<IPreferenceStore>(_store);
        Services.AddSingleton(_ => new RoleContext(Role.Observer, null));
    }

    [Fact]
    public void FrequentViewsAreDirectLinksAndAdministrationIsADisclosure()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();

        // Frequent views take one click, without opening a disclosure first.
        Assert.Equal(
            [
                "/topology", "/monitor", "/instances", "/dead-messages", "/subscriptions",
                "/event-subscriptions", "/reports",
            ],
            bar.FindAll("a.topnav-link").Select(link => link.GetAttribute("href")));

        // DMQ stays short with its full name in the tooltip.
        Assert.Equal(
            [
                "Topology", "Monitor", "Instances", "DMQ", "Subscriptions",
                "Event subscriptions", "Reports",
            ],
            bar.FindAll("a.topnav-link").Select(link => link.TextContent.Trim()));
        Assert.All(bar.FindAll("a.topnav-link"), link =>
            Assert.False(string.IsNullOrEmpty(link.GetAttribute("title"))));
        Assert.Equal(
            ["xmip", "administration"],
            bar.FindAll(".topnav-menu").Select(menu => menu.GetAttribute("data-menu")));
        Assert.All(bar.FindAll(".nav-menu-panel"), panel =>
            Assert.True(panel.HasAttribute("hidden")));
    }

    [Fact]
    public void AViewDraggedOntoAnotherTakesItsPlaceAndIsKept()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();

        // Dropping Reports on Topology makes Reports the opening view.
        bar.FindAll(".topnav-tab")[Array.IndexOf(Hrefs(bar), "/reports")].DragStart();
        bar.FindAll(".topnav-tab")[0].Drop();

        Assert.Equal("/reports", Hrefs(bar)[0]);
        Assert.Equal("/topology", Hrefs(bar)[1]);
        Assert.Equal("/reports", BarOrder.Start(new PreferenceFile(Kept).Order));
        Assert.Contains(
            "order = \"reports,topology,", File.ReadAllText(Kept), StringComparison.Ordinal);
    }

    [Fact]
    public void TheReportsAreTheViewInForceAtTheAudit()
    {
        // The Audit is a Report (the owner, 2026-12-08: *Audit should only
        // be under Reports, it is a Report of type*): at its address the
        // bar's Reports is the view in force, and no other.
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo(ScopeLink.Audit(new AuditQuery { Severity = "error" }));
        IRenderedComponent<TopNav> bar = Render<TopNav>();

        Assert.Equal(
            ["/reports"],
            bar.FindAll("a.topnav-link.active").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public void ArrangeInSettingsMovesAViewByTheKeyboardAndResetGoesBackToTheDefault()
    {
        // The owner, 2026-12-08: *The Arrange functionality shall be moved
        // to under settings* (ADR-0052, amendment of that date).
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        Assert.Empty(bar.FindAll(".topnav-move"));

        bar.Find("button.me-button").Click();
        IElement arrange = bar.Find(".settings-panel button.settings-arrange");
        Assert.Equal("false", arrange.GetAttribute("aria-pressed"));
        Assert.Contains("Me closes", arrange.GetAttribute("title"), StringComparison.Ordinal);
        arrange.Click();

        // The panel closes so nothing stands over the bar being arranged.
        Assert.Empty(bar.FindAll(".settings-panel"));
        IElement[] moves = [.. bar.FindAll(".topnav-move")];
        Assert.Equal(2 * BarOrder.Default.Count, moves.Length);
        Assert.True(moves[0].HasAttribute("disabled"), "the first view moves no further left");
        Assert.True(moves[^1].HasAttribute("disabled"), "the last view moves no further right");
        Assert.All(moves, move =>
            Assert.Equal(move.GetAttribute("aria-label"), move.GetAttribute("title")));

        bar.Find("[aria-label='Move Topology right']").Click();
        Assert.Equal(["/monitor", "/topology"], Hrefs(bar).Take(2));

        bar.Find("button.me-button").Click();
        arrange = bar.Find(".settings-panel button.settings-arrange");
        Assert.Equal("true", arrange.GetAttribute("aria-pressed"));
        IElement reset = bar.Find(".settings-panel button.settings-reset");
        Assert.Equal("The default order", reset.GetAttribute("title"));
        reset.Click();
        Assert.Equal(BarOrder.Default.Select(tab => tab.Href), Hrefs(bar));
        Assert.DoesNotContain("order", File.ReadAllText(Kept), StringComparison.Ordinal);

        // Arrange chosen again ends it.
        bar.Find(".settings-panel button.settings-arrange").Click();
        Assert.Empty(bar.FindAll(".topnav-move"));
        Assert.Empty(bar.FindAll(".settings-panel"));
    }

    [Fact]
    public void TheBarHoldsNoArrangeButtonAndItsViewsAreOneStripBesideTheCog()
    {
        // Arrange and Reset stay in Settings. The strip holds task menus, wrapping onto rows
        // where the bar runs out of room, the logo and the cog outside it
        // (xmip.css, StylesheetTest).
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, s_configure));

        Assert.DoesNotContain(
            bar.FindAll("nav.topnav button"),
            button => button.TextContent.Trim() is "Arrange" or "Reset");
        Assert.Equal(
            BarOrder.Default.Select(tab => tab.Href),
            Hrefs(bar));
        Assert.Single(bar.FindAll("[data-menu='administration'] a[href='/cluster-files']"));
        Assert.Single(bar.FindAll("nav.topnav > .settings"));
        Assert.Single(bar.FindAll("nav.topnav > .visualize-button + .settings"));
        Assert.Empty(bar.FindAll(".topnav-views .visualize-button"));
        Assert.Single(bar.FindAll("nav.topnav > [data-menu='xmip'] button img.logo"));
    }

    [Fact]
    public void MeOpensPersonalSettingsWhereTheThemeIsChosenAndKept()
    {
        IRenderedComponent<Themed> page = Render<Themed>(parameters => parameters
            .AddChildContent<TopNav>());
        Assert.Equal("system", page.Find(".themed").GetAttribute("data-theme"));

        // Until 2026-11-25 the theme was a button on the bar; now the bar
        // holds Me with rights and personal settings (ADR-0052, amendment 2026-12-15).
        IElement cog = page.Find("nav.topnav button.me-button");
        Assert.Equal("Me", cog.GetAttribute("aria-label"));
        Assert.Equal("false", cog.GetAttribute("aria-expanded"));
        Assert.Empty(page.FindAll(".settings-panel"));
        Assert.DoesNotContain(
            page.FindAll("nav.topnav button"),
            button => Themes.Contains(button.TextContent.Trim()));

        cog.Click();
        cog = page.Find("button.me-button");
        Assert.Equal("true", cog.GetAttribute("aria-expanded"));
        Assert.Equal(page.Find(".settings-panel").Id, cog.GetAttribute("aria-controls"));
        IElement row = page.Find(".settings-panel .settings-row");
        Assert.Equal("Theme", page.Find($"#{row.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal(Themes, ThemeButtons(page).Select(choice => choice.TextContent.Trim()));
        Assert.All(ThemeButtons(page), choice =>
            Assert.False(string.IsNullOrEmpty(choice.GetAttribute("title")), "a tooltip"));
        Assert.Equal(["true", "false", "false"], Pressed(page));

        // The theme in force is not kept again.
        ThemeButtons(page)[0].Click();
        Assert.False(File.Exists(Kept), "the system's theme, chosen again, writes nothing");

        ThemeButtons(page)[1].Click();
        Assert.Equal("light", page.Find(".themed").GetAttribute("data-theme"));
        ThemeButtons(page)[2].Click();

        page.WaitForAssertion(() =>
            Assert.Equal("dark", page.Find(".themed").GetAttribute("data-theme")));
        Assert.Equal(["false", "false", "true"], Pressed(page));
        Assert.Contains("choice = \"dark\"", File.ReadAllText(Kept), StringComparison.Ordinal);
        Assert.Equal(Theme.Dark, new PreferenceFile(Kept).Chosen(Choices.Theme));
    }

    [Fact]
    public void SettingsCloseByTheCogByEscapeAndByAPressOutside()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        // The cog's reference, as the first render marks it: a later render
        // keeps the element and no longer marks it.
        string? reference = bar.Find("button.me-button").GetAttribute(Reference);
        Assert.False(string.IsNullOrEmpty(reference), "the cog is referenced");

        bar.Find("button.me-button").Click();
        bar.Find("button.me-button").Click();
        Assert.Empty(bar.FindAll(".settings-panel"));

        // Escape from within the panel closes it, and focus goes back to the
        // cog, the element the operator opened it from.
        bar.Find("button.me-button").Click();
        bar.Find(".settings-choice").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(bar.FindAll(".settings-panel"));
        Assert.Equal("false", bar.Find("button.me-button").GetAttribute("aria-expanded"));
        ElementReference focused =
            (ElementReference)JSInterop.VerifyFocusAsyncInvoke().Arguments[0]!;
        Assert.Equal(reference, focused.Id);

        bar.Find("button.me-button").Click();
        bar.Find(".settings-backdrop").Click();
        Assert.Empty(bar.FindAll(".settings-panel"));
    }

    [Fact]
    public void AdministrationContainsManagementAndSettingsContainsOnlyPreferences()
    {
        // Administration is separate from personal preferences. The host
        // contributes its tools under the same menu and its own role gates.
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, s_configure));
        bar.Find("[data-menu='administration'] button").Click();
        IElement panel = bar.Find("[data-menu='administration'] .nav-menu-panel");
        Assert.False(panel.HasAttribute("hidden"));
        IElement[] links = [.. panel.QuerySelectorAll("a.nav-menu-link")];
        Assert.Equal(
            [
                "/configuration", "/cluster-files", "/parties", "/secrets",
                "/secrets?kind=password", "/secrets?kind=key", "/secrets?kind=certificate",
            ],
            links.Select(link => link.GetAttribute("href")));
        Assert.Equal(
            [
                "View configuration", "Cluster configurations", "Parties", "All secrets",
                "Passwords, API keys and tokens", "Private keys", "Certificate bundles",
            ],
            links.Select(link => link.TextContent.Trim()));
        Assert.All(links, link =>
            Assert.False(string.IsNullOrEmpty(link.GetAttribute("title")), "a tooltip"));

        links[1].Click();
        Assert.True(bar.Find("[data-menu='administration'] .nav-menu-panel")
            .HasAttribute("hidden"));
        bar.Find("button.me-button").Click();
        Assert.Empty(bar.FindAll(".settings-panel a"));
        Assert.Empty(bar.FindAll("#settings-manage"));
    }

    [Fact]
    public void EveryRoleIsDescribed()
    {
        Assert.All(
            Enum.GetValues<Role>(),
            role => Assert.False(string.IsNullOrEmpty(role.Describe()), $"{role}"));
    }

    [Fact]
    public void OnlyOneTaskMenuOrSettingsIsOpenAtATime()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        bar.Find("[data-menu='administration'] button.nav-menu-toggle").Click();
        Assert.False(bar.Find("#navigation-administration").HasAttribute("hidden"));

        bar.Find("button.me-button").Click();
        Assert.All(bar.FindAll(".nav-menu-panel"), panel =>
            Assert.True(panel.HasAttribute("hidden")));
        Assert.Single(bar.FindAll(".settings-panel"));

        bar.Find("[data-menu='administration'] button.nav-menu-toggle").Click();
        Assert.Empty(bar.FindAll(".settings-panel"));
        Assert.False(bar.Find("#navigation-administration").HasAttribute("hidden"));
        bar.Find("a.topnav-link[href='/monitor']").Click();
        Assert.True(bar.Find("#navigation-administration").HasAttribute("hidden"));
    }

    [Fact]
    public void EscapeClosesTheMenuAndReturnsFocusToItsButton()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        string? reference = bar.Find("[data-menu='administration'] button")
            .GetAttribute(Reference);
        bar.Find("[data-menu='administration'] button").Click();

        bar.Find("#navigation-administration a").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.True(bar.Find("#navigation-administration").HasAttribute("hidden"));
        ElementReference focused =
            (ElementReference)JSInterop.VerifyFocusAsyncInvoke().Arguments[0]!;
        Assert.Equal(reference, focused.Id);
    }

    [Fact]
    public void APressOutsideClosesTheTaskMenu()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();
        bar.Find("[data-menu='administration'] button").Click();

        bar.Find(".nav-menu-backdrop").Click();

        Assert.True(bar.Find("#navigation-administration").HasAttribute("hidden"));
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        await base.DisposeAsyncCore();
        _folder.Dispose();
    }

    private string Kept => Path.Combine(_folder.Path, "desktop", PreferenceFile.Name);

    // The themes Settings offers, by the names the rule gives them.
    private static string[] Themes => [.. Choices.Theme.Offers.Select(offer => offer.Name)];

    private static string?[] Hrefs(IRenderedComponent<TopNav> bar)
    {
        return [.. bar.FindAll(".topnav-tab").Select(tab =>
            tab.QuerySelector("a")?.GetAttribute("href"))];
    }

    // The theme's choices, its row's.
    private static IElement[] ThemeButtons(IRenderedComponent<Themed> page)
    {
        return [.. page.FindAll(ThemeChoices)];
    }

    private static string?[] Pressed(IRenderedComponent<Themed> page)
    {
        return [.. ThemeButtons(page).Select(choice => choice.GetAttribute("aria-pressed"))];
    }
}
