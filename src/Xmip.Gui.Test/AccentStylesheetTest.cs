using System.Globalization;
using System.Text.RegularExpressions;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Test;

/// <summary>
/// The accent the operator chooses in Settings (ADR-0052, amendment
/// 2026-12-08; the owner, the same day: <i>Under settings one should be able
/// to select color, the logo shall always be green but the rest should be
/// configurable</i>; and later the same day: <i>The accent colors offered are
/// too few, Black on White (inverts depending on Dark Mode or not, call it
/// monochrome), blue, brown, yellow</i>). The sheet paints every color
/// offered by its own tokens, each readable at WCAG AA, 4.5 to 1, in the
/// light theme and in the dark one: the bar's accent on the ink bar, the
/// text on the accent, the deep cut and the tint. The text on an accent is
/// the accent's own, and the bar reads the bar's accent; the brand's green
/// is declared once and no accent sets it; and nothing paints the logo, an
/// image in the brand's own green.
/// </summary>
public sealed partial class AccentStylesheetTest
{
    private const double Readable = 4.5D;

    private static readonly IReadOnlyList<CssRule> s_rules = Stylesheet.Gui.Rules;

    // The root's own tokens: every rule written for :root alone.
    private static readonly CssRule[] s_root =
        [.. s_rules.Where(rule => rule.Selectors.SequenceEqual([":root"]))];

    [Fact]
    public void TheLogoIsTheBrandsGreenWhateverAccentIsChosen()
    {
        // The brand is declared once, on the root, and no rule sets it again,
        // an accent's least of all.
        CssRule brand = Assert.Single(s_rules, rule => rule.Declares("--brand"));
        Assert.Equal("#75c93b", brand.Value("--brand"), ignoreCase: true);
        Assert.Equal([":root"], brand.Selectors);

        // The logo is an image in that green, and no rule paints it: none
        // gives it a color, a filter, a mask or a token.
        CssRule[] logo =
        [
            .. s_rules.Where(rule => rule.Selectors.Any(selector =>
                selector.Contains(".logo", StringComparison.Ordinal))),
        ];
        Assert.NotEmpty(logo);
        Assert.All(logo, rule =>
        {
            Assert.DoesNotContain(
                rule.Values, value => value.Contains("var(--", StringComparison.Ordinal));
            Assert.DoesNotContain(
                rule.Declarations,
                declared => declared.Property
                    is "color" or "background" or "filter" or "mask" or "fill" or "opacity");
        });
    }

    [Fact]
    public void EveryColorOfferedIsPaintedAndReadsAtAaInBothThemes()
    {
        // Ink is one color in either theme: the bar's ground.
        (string ink, _) = Token(s_root, "ink");
        (string textLight, string textDark) = Token(s_root, "text");
        (string paperLight, string paperDark) = Token(s_root, "paper");
        (string groundLight, string groundDark) = Token(s_root, "ground");

        // The bar's accent and the text on the accent follow each accent by
        // one rule, and an accent that sets its own comes after it.
        CssRule following = Assert.Single(
            s_rules, rule => rule.Selectors.SequenceEqual([":root", "[data-accent]"]));
        Assert.Equal(("var(--accent)", "var(--accent)"), Token([following], "accent-bar"));
        Assert.Equal(("var(--ink)", "var(--ink)"), Token([following], "on-accent"));

        foreach (Offered offer in Choices.Accent.Offers)
        {
            CssRule rule = Assert.Single(
                s_rules, rule => rule.Selects($"[data-accent=\"{offer.Word}\"]"));
            (string accentLight, string accentDark) = Token([rule], "accent");
            (string deepLight, string deepDark) = Token([rule], "accent-deep");
            (string tintLight, string tintDark) = Token([rule], "accent-tint");
            bool ownBar = rule.Declares("--accent-bar");
            bool ownText = rule.Declares("--on-accent");
            (string onLight, string onDark) = ownText ? Token([rule], "on-accent") : (ink, ink);
            Assert.True(
                !(ownBar || ownText) || rule.At > following.At,
                $"{offer.Word} sets its own after the rule it overrides");

            // The bar's accent is a ground for ink and ink's ground holds it:
            // the chosen view on the bar, its hover, the cog and the bar's
            // edge. Contrast reads both ways, so this is the chosen view's
            // ink on it too.
            string bar = ownBar ? Token([rule], "accent-bar").Light : accentLight;
            Assert.True(Contrast(Resolved(bar), ink) >= Readable, $"{offer.Word} on the ink bar");

            foreach (bool dark in (bool[])[false, true])
            {
                string theme = dark ? "dark" : "light";
                string cut = dark ? deepDark : deepLight;
                string under = dark ? tintDark : tintLight;

                // The text on the accent's ground reads on it: a primary
                // button, a badge, the cluster in view.
                Assert.True(
                    Contrast(Resolved(dark ? accentDark : accentLight), dark ? onDark : onLight)
                        >= Readable,
                    $"the text on {offer.Word} in the {theme} theme");

                // The deeper cut is text on the page's paper, its ground and
                // the tint; the tint is a ground beneath the page's text.
                Assert.True(
                    Contrast(cut, dark ? paperDark : paperLight) >= Readable,
                    $"{offer.Word}'s deep cut on {theme} paper");
                Assert.True(
                    Contrast(cut, dark ? groundDark : groundLight) >= Readable,
                    $"{offer.Word}'s deep cut on the {theme} ground");
                Assert.True(
                    Contrast(cut, under) >= Readable,
                    $"{offer.Word}'s deep cut on its {theme} tint");
                Assert.True(
                    Contrast(dark ? textDark : textLight, under) >= Readable,
                    $"the {theme} text on {offer.Word}'s tint");
            }
        }
    }

    [Fact]
    public void NothingButTheAccentRulesNamesAnAccentsColor()
    {
        // Every rule that paints by the accent reads its tokens and never
        // writes a color of its own beside them; the moods keep theirs.
        foreach (CssRule rule in s_rules.Where(rule => Names(rule, "var(--accent")))
        {
            Assert.DoesNotContain(rule.Values, value => Hex().IsMatch(value));
        }

        Assert.DoesNotContain(s_rules, rule =>
            rule.Selectors.Any(selector =>
                selector.Contains(".status.ok", StringComparison.Ordinal))
            && Names(rule, "--accent"));
    }

    [Fact]
    public void TheTextOnAnAccentIsTheAccentsOwnAndTheBarReadsTheBarsAccent()
    {
        // On the page the text on the accent's ground is the accent's own,
        // ink on a color and white on Monochrome's black; on the bar the
        // bar's accent is the ground and ink the text, which the bar's check
        // holds (EveryColorOfferedIsPaintedAndReadsAtAaInBothThemes).
        CssRule[] grounds =
        [
            .. s_rules.Where(rule =>
                (rule.Says("background", "var(--accent)")
                    || rule.Says("background", "var(--accent-bar)"))
                && rule.Declares("color")),
        ];
        Assert.Contains(grounds, rule => rule.Selects(".cfg button.primary"));
        Assert.Contains(grounds, rule => rule.Selects(
            ".topnav-menu:has(.nav-menu-link.active) > .nav-menu-toggle"));
        Assert.All(grounds, rule => Assert.Equal(
            Names(rule, "var(--accent-bar)") ? "var(--ink)" : "var(--on-accent)",
            rule.Value("color")));

        // Every rule on the ink bar that reads an accent reads the bar's:
        // the chosen view, its hover, the ‹ and ›, the cog and the bar's
        // edge. Monochrome's page accent is black in the light theme, which
        // the ink bar would swallow.
        CssRule[] bar =
        [
            .. s_rules.Where(rule =>
                Names(rule, "var(--accent")
                && rule.Selectors.Any(selector =>
                    selector.StartsWith(".topnav", StringComparison.Ordinal)
                    || selector.StartsWith(".settings-cog", StringComparison.Ordinal))),
        ];
        Assert.Contains(bar, rule => rule.Selects(".topnav"));
        Assert.Contains(bar, rule => rule.Selects(".settings-cog[aria-expanded=\"true\"]"));
        Assert.All(bar, rule =>
            Assert.DoesNotContain(rule.Values, value => PageAccent().IsMatch(value)));
    }

    // Whether any value `rule` declares names `text`.
    private static bool Names(CssRule rule, string text)
    {
        return rule.Values.Any(value => value.Contains(text, StringComparison.Ordinal));
    }

    // A token's light value and its dark one, from the first of `rules` that
    // declares it; one value where it has one.
    private static (string Light, string Dark) Token(IEnumerable<CssRule> rules, string name)
    {
        string? value =
            rules.Select(rule => rule.Value($"--{name}")).OfType<string>().FirstOrDefault();
        Assert.True(value is not null, $"--{name} is declared");
        Match both = LightDark().Match(value);

        return both.Success
            ? (both.Groups["light"].Value, both.Groups["dark"].Value)
            : (value, value);
    }

    // A value as written, or the root token it names.
    private static string Resolved(string value)
    {
        Match named = Regex.Match(value, @"^var\(--(?<name>[\w-]+)\)$");

        if (!named.Success)
        {
            return value;
        }

        (string light, _) = Token(s_root, named.Groups["name"].Value);

        return light;
    }

    // WCAG 2's contrast of two colors written #rrggbb.
    private static double Contrast(string one, string two)
    {
        double first = Luminance(one);
        double second = Luminance(two);

        return (Math.Max(first, second) + 0.05D) / (Math.Min(first, second) + 0.05D);
    }

    private static double Luminance(string color)
    {
        double Channel(int at)
        {
            int read = int.Parse(
                color.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double value = read / 255D;

            return value <= 0.04045D ? value / 12.92D : Math.Pow((value + 0.055D) / 1.055D, 2.4D);
        }

        return (0.2126D * Channel(1)) + (0.7152D * Channel(3)) + (0.0722D * Channel(5));
    }

    [GeneratedRegex("#[0-9a-fA-F]{3,8}\\b")]
    private static partial Regex Hex();

    // A token written for both themes, light-dark(#rrggbb, #rrggbb), its
    // whitespace already collapsed.
    [GeneratedRegex(@"^light-dark\( ?(?<light>#[0-9a-fA-F]{6}) ?, ?(?<dark>#[0-9a-fA-F]{6}) ?\)$")]
    private static partial Regex LightDark();

    // The page's accent, its deep cut or its tint: never on the ink bar.
    [GeneratedRegex(@"var\(--accent(-deep|-tint)?\)")]
    private static partial Regex PageAccent();
}
