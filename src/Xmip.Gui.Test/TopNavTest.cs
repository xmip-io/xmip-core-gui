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
/// One navigation for both hosts: the seven views in the operator's own
/// order, and Settings' Manage row with the Configuration, the Secrets and
/// what a host adds; every role is described in one set of words, which the
/// status bar shows since 2026-11-25 (<see cref="StatusBarTest"/>). Until
/// 2026-09-27 the web host and the desktop each wrote the bar and worded the
/// Observer differently; since 2026-11-12 an operator arranges the views
/// (ADR-0052, amendment of that date), kept here by the desktop's store, a
/// local TOML file; since 2026-11-25 the bar's cog opens the operator's
/// Settings, where the theme is chosen (ADR-0052, amendment of that date);
/// and since 2026-12-08 Arrange and Reset are there too, off the bar, and
/// the administration with them (amendment of that date).
/// </summary>
public sealed class TopNavTest : BunitContext
{
    // The attribute bUnit marks a referenced element with.
    private const string Reference = "blazor:elementreference";

    // The theme's row's choices in the Settings panel; the views' row follows.
    private const string ThemeChoices =
        ".settings-panel [aria-labelledby='settings-theme'] .settings-choice";

    // A link a host adds, as the Desktop adds its own.
    private const string Configure =
        "<a class=\"settings-link\" href=\"/configure\" title=\"Configure: edit cluster.xmip\">"
        + "Configure</a>";

    // Made here; the store's own folder beneath it is the store's to make.
    private readonly TestFolder _folder = new("bar");

    private readonly PreferenceFile _store;

    public TopNavTest()
    {
        _store = new PreferenceFile(Kept);
        Services.AddSingleton<IPreferenceStore>(_store);
    }

    [Fact]
    public void TheBarLinksTheSevenViewsInOrder()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();

        // The owner's order of usage and need, as he listed the views
        // (ADR-0052, amendment 2026-12-08; the owner, the same day: *It
        // should be in the order of usage and need*), the Instances of each
        // Work Process (ADR-0066, amendment 2026-11-25) and the Reports
        // offered an Observer too (ADR-0072, amendment 2026-11-10). The
        // Audit is a Report and the Configuration and the Secrets are
        // Settings': none is on the bar.
        Assert.Equal(
            [
                "/monitor", "/dead-messages", "/topology", "/instances", "/subscriptions",
                "/event-subscriptions", "/reports",
            ],
            bar.FindAll("a.topnav-link").Select(link => link.GetAttribute("href")));

        // The Dead Message Queue is short on the bar, whole as its tooltip
        // (the owner, 2026-12-05: *in the GUI use DMQ for Dead Message Queue
        // … Use tools we have, tooltips*); the Event subscriptions are whole
        // again since the bar holds fewer views (the owner, 2026-12-08: *I
        // think we now can take back the full name*), in the word the
        // terminology gives them; a name shown whole needs no tooltip saying
        // it again.
        Assert.Equal(
            [
                "Monitor", "DMQ", "Topology", "Instances", "Subscriptions",
                "Event subscriptions", "Reports",
            ],
            bar.FindAll("a.topnav-link").Select(link => link.TextContent.Trim()));
        Assert.Equal(
            [null, "Dead Message Queue", null, null, null, null, null],
            bar.FindAll("a.topnav-link").Select(link => link.GetAttribute("title")));
    }

    [Fact]
    public void AViewDraggedOntoAnotherTakesItsPlaceAndIsKept()
    {
        IRenderedComponent<TopNav> bar = Render<TopNav>();

        // The Reports dropped on the Monitor: first, and the bare address's.
        bar.FindAll(".topnav-tab")[Array.IndexOf(Hrefs(bar), "/reports")].DragStart();
        bar.FindAll(".topnav-tab")[0].Drop();

        Assert.Equal("/reports", Hrefs(bar)[0]);
        Assert.Equal("/monitor", Hrefs(bar)[1]);
        Assert.Equal("/reports", BarOrder.Start(new PreferenceFile(Kept).Order));
        Assert.Contains(
            "order = \"reports,monitor,", File.ReadAllText(Kept), StringComparison.Ordinal);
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

        bar.Find("button.settings-cog").Click();
        IElement arrange = bar.Find(".settings-panel button.settings-arrange");
        Assert.Equal("false", arrange.GetAttribute("aria-pressed"));
        Assert.Contains("Settings closes", arrange.GetAttribute("title"), StringComparison.Ordinal);
        arrange.Click();

        // The panel closes so nothing stands over the bar being arranged.
        Assert.Empty(bar.FindAll(".settings-panel"));
        IElement[] moves = [.. bar.FindAll(".topnav-move")];
        Assert.Equal(2 * BarOrder.Default.Count, moves.Length);
        Assert.True(moves[0].HasAttribute("disabled"), "the first view moves no further left");
        Assert.True(moves[^1].HasAttribute("disabled"), "the last view moves no further right");
        Assert.All(moves, move =>
            Assert.Equal(move.GetAttribute("aria-label"), move.GetAttribute("title")));

        bar.Find("[aria-label='Move Monitor right']").Click();
        Assert.Equal(["/dead-messages", "/monitor"], Hrefs(bar).Take(2));

        bar.Find("button.settings-cog").Click();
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
        // Arrange and Reset are Settings' since 2026-12-08, as are the host's
        // links, and the strip holds the views alone, wrapping onto rows
        // where the bar runs out of room, the logo and the cog outside it
        // (xmip.css, StylesheetTest).
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, Configure));

        Assert.DoesNotContain(
            bar.FindAll("nav.topnav button"),
            button => button.TextContent.Trim() is "Arrange" or "Reset");
        Assert.Equal(
            BarOrder.Default.Select(tab => tab.Href),
            bar.FindAll("nav.topnav > .topnav-views > .topnav-tab > a")
                .Select(link => link.GetAttribute("href")));
        Assert.Empty(bar.FindAll("nav.topnav a[href='/configure']"));
        Assert.Single(bar.FindAll("nav.topnav > .settings"));
        Assert.Single(bar.FindAll("nav.topnav > img.logo"));
    }

    [Fact]
    public void TheCogOpensSettingsWhereTheThemeIsChosenAndKept()
    {
        IRenderedComponent<Themed> page = Render<Themed>(parameters => parameters
            .AddChildContent<TopNav>());
        Assert.Equal("system", page.Find(".themed").GetAttribute("data-theme"));

        // Until 2026-11-25 the theme was a button on the bar; now the bar
        // holds a cog named Settings, closed (ADR-0052, amendment 2026-11-25).
        IElement cog = page.Find("nav.topnav button.settings-cog");
        Assert.Equal("Settings", cog.GetAttribute("aria-label"));
        Assert.Equal("false", cog.GetAttribute("aria-expanded"));
        Assert.Empty(page.FindAll(".settings-panel"));
        Assert.DoesNotContain(
            page.FindAll("nav.topnav button"),
            button => Themes.Contains(button.TextContent.Trim()));

        cog.Click();
        cog = page.Find("button.settings-cog");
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
        string? reference = bar.Find("button.settings-cog").GetAttribute(Reference);
        Assert.False(string.IsNullOrEmpty(reference), "the cog is referenced");

        bar.Find("button.settings-cog").Click();
        bar.Find("button.settings-cog").Click();
        Assert.Empty(bar.FindAll(".settings-panel"));

        // Escape from within the panel closes it, and focus goes back to the
        // cog, the element the operator opened it from.
        bar.Find("button.settings-cog").Click();
        bar.Find(".settings-choice").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(bar.FindAll(".settings-panel"));
        Assert.Equal("false", bar.Find("button.settings-cog").GetAttribute("aria-expanded"));
        ElementReference focused =
            (ElementReference)JSInterop.VerifyFocusAsyncInvoke().Arguments[0]!;
        Assert.Equal(reference, focused.Id);

        bar.Find("button.settings-cog").Click();
        bar.Find(".settings-backdrop").Click();
        Assert.Empty(bar.FindAll(".settings-panel"));
    }

    [Fact]
    public void SettingsManageRowLinksTheAdministrationThenWhatTheHostAdds()
    {
        // The owner, 2026-12-08: *Configuration and Secrets can move to
        // Settings as the lost Authorities and Certificates* (ADR-0052,
        // amendment of that date). Manage is Settings' last row: the
        // Configuration and the Secrets on every host, then the host's own,
        // each saying in its tooltip what it opens; to follow one closes the
        // panel.
        IRenderedComponent<TopNav> bar = Render<TopNav>(parameters => parameters
            .Add(nav => nav.Links, Configure));
        bar.Find("button.settings-cog").Click();

        IElement row = bar.FindAll(".settings-panel .settings-row")[^1];
        Assert.Equal("Manage", row.QuerySelector(".settings-name")?.TextContent);
        IElement[] links = [.. row.QuerySelectorAll("a.settings-link")];
        Assert.Equal(
            ["/configuration", "/secrets", "/configure"],
            links.Select(link => link.GetAttribute("href")));
        Assert.Equal(
            ["Configuration", "Secrets", "Configure"],
            links.Select(link => link.TextContent.Trim()));
        Assert.All(links, link =>
            Assert.False(string.IsNullOrEmpty(link.GetAttribute("title")), "a tooltip"));

        links[1].Click();
        Assert.Empty(bar.FindAll(".settings-panel"));
        Assert.Equal("false", bar.Find("button.settings-cog").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void EveryRoleIsDescribed()
    {
        Assert.All(
            Enum.GetValues<Role>(),
            role => Assert.False(string.IsNullOrEmpty(role.Describe()), $"{role}"));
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
        return [.. bar.FindAll("a.topnav-link").Select(link => link.GetAttribute("href"))];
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
