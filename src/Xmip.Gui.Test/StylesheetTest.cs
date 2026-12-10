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
    private static readonly string Sheet =
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixture", "xmip.css"));

    // Every rule of the sheet, each of a media query's on its own.
    private static readonly IReadOnlyList<Match> Rules = Rule().Matches(Sheet);

    [Fact]
    public void EveryColorTheRuntimeNamesIsPaintedByItsOwnToken()
    {
        foreach (HealthState mood in Enum.GetValues<HealthState>())
        {
            string color = English.Color(mood);

            // The rule, however Format Document lays it out (ADR-0021,
            // amendment 2026-12-09).
            Assert.True(Says($".{color}", $"--mood: var(--{color});"), color);
        }
    }

    [Fact]
    public void NoRuleGivesAMoodAColorToken()
    {
        string[] colors = [.. Enum.GetValues<HealthState>().Select(English.Color).Distinct()];

        foreach (Match rule in Rule().Matches(Sheet))
        {
            string selector = rule.Groups["selector"].Value;
            string body = rule.Groups["body"].Value;
            string[] moods =
            [
                .. Enum.GetValues<HealthState>()
                    .Select(English.Mood)
                    .Where(word => Regex.IsMatch(selector, $@"\.{word}\b")),
            ];

            if (moods.Length == 0)
            {
                continue;
            }

            Assert.DoesNotContain(
                colors,
                color => body.Contains($"var(--{color})", StringComparison.Ordinal));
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
        Match[] reports =
        [
            .. Rule().Matches(Sheet).Where(rule =>
                rule.Groups["selector"].Value.Contains(".report-", StringComparison.Ordinal)
                || rule.Groups["selector"].Value.Trim() == ".icon"),
        ];

        Assert.Contains(reports, rule =>
            rule.Groups["selector"].Value.Trim() == ".report-kind"
            && rule.Groups["body"].Value.Contains("var(--muted)", StringComparison.Ordinal));
        Assert.Contains(reports, rule =>
            rule.Groups["selector"].Value.Trim() == ".icon"
            && rule.Groups["body"].Value.Contains("stroke: currentColor", StringComparison.Ordinal)
            && rule.Groups["body"].Value.Contains("fill: none", StringComparison.Ordinal));
        Assert.All(reports, rule =>
        {
            string body = rule.Groups["body"].Value;
            string selector = rule.Groups["selector"].Value;

            Assert.DoesNotMatch(Hex(), body);
            Assert.DoesNotContain(
                colors, color => body.Contains($"var(--{color})", StringComparison.Ordinal));

            if (selector.Contains("report-kind", StringComparison.Ordinal)
                || selector.Contains("report-icon", StringComparison.Ordinal)
                || selector.Trim() == ".icon")
            {
                Assert.DoesNotContain("--brand", body, StringComparison.Ordinal);
                Assert.DoesNotContain("--accent", body, StringComparison.Ordinal);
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
        Assert.True(Says(".why-line .why", "flex-wrap: nowrap"));
        Assert.True(Says(".why-line .why", "white-space: nowrap"));
        Assert.True(Says(".stage .why-line", "height: 1lh"));
        Assert.True(Says(".cluster .why-line", "height: 1lh"));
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
        Assert.True(Says(".topnav-link", "white-space: nowrap"));
        Assert.True(Says(".topnav-tab", "flex: none"));
        Assert.True(Says(".topnav .logo, .settings", "flex: none"));
        Assert.True(Says(".topnav-views", "flex-wrap: wrap"));
        Assert.True(Says(".topnav-views", "min-width: 0"));
        Assert.True(Says(".settings", "align-self: stretch"));
        Assert.True(Says(".status-bar", "white-space: nowrap"));
        Assert.True(Says(".status-bar", "overflow-x: auto"));

        // Neither the bar nor its strip scrolls sideways: the strip wraps
        // instead, and a scroller round the bar would clip the panel
        // standing beneath the cog.
        Assert.DoesNotContain(Rules, rule =>
            Selector(rule) is ".topnav" or ".topnav-views"
            && rule.Groups["body"].Value.Contains("overflow", StringComparison.Ordinal));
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
        const string Foot = "bottom: calc(var(--status-bar) + env(safe-area-inset-bottom))";
        Assert.True(Says(".topology-legend", "position: sticky"));
        Assert.True(Says(".topology-legend", Foot));
        Assert.True(Says(".topology-legend", "background: var(--paper)"));
        Assert.True(Says(".topology-canvas", "overflow: clip"));
        Assert.False(Says(".topology-canvas", "overflow: hidden"));
        Assert.True(Says(".themed:has(> .topology-layout)", "height: 100dvh"));
        Assert.True(Says(".themed > .topology-layout", "min-height: 0"));
        Assert.True(Says(".topology-canvas svg", "flex: 1 1 0"));
        Assert.True(Says(".topology-legend", "flex: none"));
        Assert.True(Says(".topology-inspector", "overflow-y: auto"));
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

    // The last track of the grid a rule written for exactly that selector
    // lays out.
    private static string LastTrack(string selector)
    {
        Match grid = Rules
            .Where(rule => Selector(rule) == selector)
            .Select(rule => GridColumns().Match(rule.Groups["body"].Value))
            .First(found => found.Success);

        return grid.Groups["tracks"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];
    }

    // A rule's selector, its comments taken out.
    private static string Selector(Match rule)
    {
        return Comment().Replace(rule.Groups["selector"].Value, string.Empty).Trim();
    }

    // Whether a rule written for exactly that selector says the declaration.
    private static bool Says(string selector, string declaration)
    {
        return Rules.Any(rule =>
            Selector(rule) == selector
            && rule.Groups["body"].Value.Contains(declaration, StringComparison.Ordinal));
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    // A rule's body holds no brace, so a media query's opening is never read
    // as a selector with its first rule in its body: each rule inside it is
    // read on its own.
    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    [GeneratedRegex("#[0-9a-fA-F]{3,8}\\b")]
    private static partial Regex Hex();

    [GeneratedRegex(@"grid-template-columns:\s*(?<tracks>[^;]+);")]
    private static partial Regex GridColumns();
}
