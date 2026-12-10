using System.Text.RegularExpressions;
using Xmip.Abi.Operate;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The stylesheet paints a color's name and never decides which mood is which
/// color: that is the runtime's (<c>observe::Health::color</c>, ADR-0041), and
/// until 2026-09-24 the sheet held a table of its own beside it.
/// </summary>
public sealed partial class StylesheetTest
{
    private static readonly Stylesheet s_sheet = Stylesheet.Gui;

    [Fact]
    public void EveryColorTheRuntimeNamesIsPaintedByItsOwnToken()
    {
        foreach (HealthState mood in Enum.GetValues<HealthState>())
        {
            string color = English.Color(mood);

            // The rule, however Format Document lays it out (ADR-0021,
            // amendment 2026-12-09).
            Assert.True(
                s_sheet.Says($".{color}", "--mood", $"var(--{color})"),
                $".{color} paints --mood by --{color}");
        }
    }

    [Fact]
    public void NoRuleGivesAMoodAColorToken()
    {
        string[] colors = [.. Enum.GetValues<HealthState>().Select(English.Color).Distinct()];
        string[] moods = [.. Enum.GetValues<HealthState>().Select(English.Mood)];

        foreach (CssRule rule in s_sheet.Rules)
        {
            if (!rule.Selectors.Any(selector =>
                moods.Any(word => Regex.IsMatch(selector, $@"\.{word}\b"))))
            {
                continue;
            }

            Assert.DoesNotContain(colors, color => Names(rule, $"var(--{color})"));
        }
    }

    [Fact]
    public void AnElementInAMoodCarriesTheMoodAndItsColorsName()
    {
        Assert.Equal(
            $"{English.Mood(HealthState.Done)} {English.Color(HealthState.Done)}",
            MoodClass.Of(HealthState.Done));
        Assert.Equal("none", MoodClass.Of([]));
    }

    [Fact]
    public void AReportsKindIsDrawnInTheTextsOwnColorNeverTheBrandOrAMood()
    {
        // The icon and the words beside it (ADR-0072, amendment 2026-11-10):
        // painted by tokens and the text's own color, never a written
        // color, the brand or a mood's color. The icon's paint is every
        // icon's, the one .icon rule (ADR-0052, amendment 2026-11-25).
        string[] colors = [.. Enum.GetValues<HealthState>().Select(English.Color).Distinct()];
        CssRule[] reports =
        [
            .. s_sheet.Rules.Where(rule =>
                rule.Selects(".icon")
                || rule.Selectors.Any(selector =>
                    selector.Contains(".report-", StringComparison.Ordinal))),
        ];

        Assert.Contains(reports, rule =>
            rule.Selects(".report-kind") && Names(rule, "var(--muted)"));
        Assert.Contains(reports, rule =>
            rule.Selects(".icon")
            && rule.Says("stroke", "currentColor")
            && rule.Says("fill", "none"));
        Assert.All(reports, rule =>
        {
            Assert.DoesNotContain(rule.Values, value => Hex().IsMatch(value));
            Assert.DoesNotContain(colors, color => Names(rule, $"var(--{color})"));

            if (rule.Selects(".icon")
                || rule.Selectors.Any(selector =>
                    selector.Contains("report-kind", StringComparison.Ordinal)
                    || selector.Contains("report-icon", StringComparison.Ordinal)))
            {
                Assert.False(Names(rule, "--brand"));
                Assert.False(Names(rule, "--accent"));
            }
        });
    }

    [Fact]
    public void TheMonitorsWhyIsOneLineOfOneHeightWhateverTheMood()
    {
        // The owner, 2026-12-05: *When it bursts to something else than
        // 'Fine' it is not fine. It juggles the view*. The why never wraps,
        // and where its line is a line of its own, a stage card's last and a
        // narrow screen's top line's, the line is there and one line high
        // while there is no why to show (MonitorDrillTest).
        Assert.True(s_sheet.Says(".why-line .why", "flex-wrap", "nowrap"));
        Assert.True(s_sheet.Says(".why-line .why", "white-space", "nowrap"));
        Assert.True(s_sheet.Says(".stage .why-line", "height", "1lh"));
        Assert.True(s_sheet.Says(".cluster .why-line", "height", "1lh"));
    }

    [Fact]
    public void NoLabelOfTheBarWrapsAndItsViewsWrapOntoRowsWhereTheBarRunsOutOfRoom()
    {
        // The owner saw a label split into two rows in a narrow window on
        // 2026-12-08, the bar's tabs shrunk to their longest word, and the
        // same day: *Better if the whole row splits into multiple rows than
        // just a header, link.* No label wraps; the views keep their width
        // in one strip that wraps onto further rows, whole links moving
        // down, the cog and its panel outside it and never clipped
        // (TopNavTest); the status bar's one line scrolls as it did.
        Assert.True(s_sheet.Says(".topnav-link", "white-space", "nowrap"));
        Assert.True(s_sheet.Says(".topnav-tab", "flex", "none"));
        Assert.True(s_sheet.Says(".topnav .logo", "flex", "none"));
        Assert.True(s_sheet.Says(".settings", "flex", "none"));
        Assert.True(s_sheet.Says(".topnav-views", "flex-wrap", "wrap"));
        Assert.True(s_sheet.Says(".topnav-views", "min-width", "0"));
        Assert.True(s_sheet.Says(".settings", "align-self", "stretch"));
        Assert.True(s_sheet.Says(".status-bar", "white-space", "nowrap"));
        Assert.True(s_sheet.Says(".status-bar", "overflow-x", "auto"));

        // Neither the bar nor its strip scrolls sideways: the strip wraps
        // instead, and a scroller round the bar would clip the panel
        // standing beneath the cog.
        Assert.DoesNotContain(
            s_sheet.For(".topnav").Concat(s_sheet.For(".topnav-views")),
            rule => rule.Declarations.Any(declared =>
                declared.Property.StartsWith("overflow", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheTopologyLegendStaysAtTheViewsFootLikeTheStatusBar()
    {
        // The owner, 2026-12-09: *The labels for working lines, in the
        // bottom. They also have to stay, like the status bar.* Narrow, the
        // legend sticks just above the status bar while the page scrolls,
        // which a canvas hiding its overflow would stop, so it clips it.
        // Wide, the view fills the window above the bar: the drawing takes
        // the room left above the legend, so the legend never stands over a
        // node, and the inspector scrolls on its own.
        const string Foot = "calc(var(--status-bar) + env(safe-area-inset-bottom))";
        Assert.True(s_sheet.Says(".topology-legend", "position", "sticky"));
        Assert.True(s_sheet.Says(".topology-legend", "bottom", Foot));
        Assert.True(s_sheet.Says(".topology-legend", "background", "var(--paper)"));
        Assert.True(s_sheet.Says(".topology-canvas", "overflow", "clip"));
        Assert.False(s_sheet.Says(".topology-canvas", "overflow", "hidden"));
        Assert.True(s_sheet.Says(".themed:has(> .topology-layout)", "height", "100dvh"));
        Assert.True(s_sheet.Says(".themed > .topology-layout", "min-height", "0"));
        Assert.True(s_sheet.Says(".topology-canvas svg", "flex", "1 1 0"));
        Assert.True(s_sheet.Says(".topology-legend", "flex", "none"));
        Assert.True(s_sheet.Says(".topology-inspector", "overflow-y", "auto"));
    }

    [Fact]
    public void EveryMonitorRowGivesItsPauseOrResumeRoom()
    {
        // The demo of 2026-12-09 found a node row's Pause or Resume in a grid
        // track of no width, standing over the row's figures
        // (MonitorScopeActTest). A row needing attention and a node's row
        // keep one width for it.
        string act = LastTrack(".row");

        Assert.NotEqual("0", act);
        Assert.Equal(act, LastTrack(".nodes .row"));
    }

    // The last track of the first grid a rule for `selector` lays out.
    private static string LastTrack(string selector)
    {
        string tracks = s_sheet.For(selector)
            .Select(rule => rule.Value("grid-template-columns"))
            .OfType<string>()
            .First();

        return tracks.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];
    }

    // Whether anything `rule` declares, a property or its value, names `text`.
    private static bool Names(CssRule rule, string text)
    {
        return rule.Declarations.Any(declared =>
            declared.Property.Contains(text, StringComparison.Ordinal)
            || declared.Value.Contains(text, StringComparison.Ordinal));
    }

    [GeneratedRegex("#[0-9a-fA-F]{3,8}\\b")]
    private static partial Regex Hex();
}
