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

    // The sheet without its comments, so a rule is read by its selector.
    private static readonly string Sheet = Comment().Replace(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixture", "xmip.css")),
        string.Empty);

    private static readonly IEnumerable<Match> Rules = Rule().Matches(Sheet);

    [Fact]
    public void TheLogoIsTheBrandsGreenWhateverAccentIsChosen()
    {
        // The brand is declared once, on the root, and no rule sets it again,
        // an accent's least of all.
        Assert.Equal(
            "#75c93b",
            Assert.Single(Rules, rule => Declares(rule, "brand")).Groups["body"].Value
                .Split(';').Select(part => part.Trim())
                .Single(part => part.StartsWith("--brand:", StringComparison.Ordinal))
                ["--brand:".Length..].Trim());
        Assert.Equal(":root", Selector(Assert.Single(Rules, rule => Declares(rule, "brand"))));

        // The logo is an image in that green, and no rule paints it: none
        // gives it a color, a filter, a mask or a token.
        Match[] logo =
        [
            .. Rules.Where(rule => Selector(rule).Contains(".logo", StringComparison.Ordinal)),
        ];
        Assert.NotEmpty(logo);
        Assert.All(logo, rule =>
        {
            string body = rule.Groups["body"].Value;

            Assert.DoesNotContain("var(--", body, StringComparison.Ordinal);
            Assert.DoesNotMatch("(^|[;\\s])(color|background|filter|mask|fill|opacity)\\s*:", body);
        });
    }

    [Fact]
    public void EveryColorOfferedIsPaintedAndReadsAtAaInBothThemes()
    {
        // Ink is one color in either theme: the bar's ground.
        (string ink, _) = Token(Root(), "ink");
        (string textLight, string textDark) = Token(Root(), "text");
        (string paperLight, string paperDark) = Token(Root(), "paper");
        (string groundLight, string groundDark) = Token(Root(), "ground");

        // The bar's accent and the text on the accent follow each accent by
        // one rule, and an accent that sets its own comes after it.
        Match following = Assert.Single(Rules, rule => Selector(rule) == ":root, [data-accent]");
        Assert.Equal(("var(--accent)", "var(--accent)"), Token(Body(following), "accent-bar"));
        Assert.Equal(("var(--ink)", "var(--ink)"), Token(Body(following), "on-accent"));

        foreach (Offered offer in Choices.Accent.Offers)
        {
            Match rule = Accent(offer.Word);
            string body = Body(rule);
            (string accentLight, string accentDark) = Token(body, "accent");
            (string deepLight, string deepDark) = Token(body, "accent-deep");
            (string tintLight, string tintDark) = Token(body, "accent-tint");
            bool ownBar = Declares(rule, "accent-bar");
            bool ownText = Declares(rule, "on-accent");
            (string onLight, string onDark) = ownText ? Token(body, "on-accent") : (ink, ink);
            Assert.True(
                !(ownBar || ownText) || rule.Index > following.Index,
                $"{offer.Word} sets its own after the rule it overrides");

            // The bar's accent is a ground for ink and ink's ground holds it:
            // the chosen view on the bar, its hover, the cog and the bar's
            // edge. Contrast reads both ways, so this is the chosen view's
            // ink on it too.
            string bar = ownBar ? Token(body, "accent-bar").Light : accentLight;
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
        foreach (Match rule in Rules.Where(rule =>
            rule.Groups["body"].Value.Contains("var(--accent", StringComparison.Ordinal)))
        {
            Assert.DoesNotMatch("#[0-9a-fA-F]{3,8}\\b", rule.Groups["body"].Value);
        }

        Assert.DoesNotContain(Rules, rule =>
            Selector(rule).Contains(".status.ok", StringComparison.Ordinal)
            && rule.Groups["body"].Value.Contains("--accent", StringComparison.Ordinal));
    }

    [Fact]
    public void TheTextOnAnAccentIsTheAccentsOwnAndTheBarReadsTheBarsAccent()
    {
        // On the page the text on the accent's ground is the accent's own,
        // ink on a color and white on Monochrome's black; on the bar the
        // bar's accent is the ground and ink the text, which the bar's check
        // holds (EveryColorOfferedIsPaintedAndReadsAtAaInBothThemes).
        Match[] grounds =
        [
            .. Rules.Where(rule => Ground().IsMatch(Body(rule)) && Text().IsMatch(Body(rule))),
        ];
        Assert.Contains(grounds, rule => Selector(rule) == ".cfg button.primary");
        Assert.Contains(grounds, rule => Selector(rule) == ".topnav-link.active");
        Assert.All(grounds, rule => Assert.Matches(
            Body(rule).Contains("var(--accent-bar)", StringComparison.Ordinal)
                ? @"(^|[;\s])color:\s*var\(--ink\)"
                : @"(^|[;\s])color:\s*var\(--on-accent\)",
            Body(rule)));

        // Every rule on the ink bar that reads an accent reads the bar's:
        // the chosen view, its hover, the ‹ and ›, the cog and the bar's
        // edge. Monochrome's page accent is black in the light theme, which
        // the ink bar would swallow.
        Match[] bar =
        [
            .. Rules.Where(rule =>
                Body(rule).Contains("var(--accent", StringComparison.Ordinal)
                && Selector(rule).Split(',').Any(part =>
                    part.Trim().StartsWith(".topnav", StringComparison.Ordinal)
                    || part.Trim().StartsWith(".settings-cog", StringComparison.Ordinal))),
        ];
        Assert.Contains(bar, rule => Selector(rule) == ".topnav");
        Assert.Contains(bar, rule => Selector(rule) == ".settings-cog[aria-expanded=\"true\"]");
        Assert.All(bar, rule => Assert.DoesNotMatch(@"var\(--accent(-deep|-tint)?\)", Body(rule)));
    }

    // Whether `rule` declares the token `name`.
    private static bool Declares(Match rule, string name)
    {
        return Regex.IsMatch(rule.Groups["body"].Value, $@"(^|[;\s])--{name}\s*:");
    }

    private static string Selector(Match rule)
    {
        return rule.Groups["selector"].Value.Trim();
    }

    private static string Body(Match rule)
    {
        return rule.Groups["body"].Value;
    }

    // The root's own tokens, every rule on :root alone.
    private static string Root()
    {
        IEnumerable<Match> root = Rules.Where(rule => Selector(rule) == ":root");

        return string.Join(';', root.Select(rule => rule.Groups["body"].Value));
    }

    // The rule that paints the accent `word`.
    private static Match Accent(string word)
    {
        return Assert.Single(Rules, rule =>
            Selector(rule).Split(',').Select(part => part.Trim())
                .Contains($"[data-accent=\"{word}\"]"));
    }

    // A token's light value and its dark one; one value where it has one.
    private static (string Light, string Dark) Token(string body, string name)
    {
        Match declared = Regex.Match(body, $@"(^|[;\s])--{name}\s*:\s*(?<value>[^;]+);?");
        Assert.True(declared.Success, $"--{name} is declared");
        string value = declared.Groups["value"].Value.Trim();
        Match both = Regex.Match(
            value,
            @"^light-dark\(\s*(?<light>#[0-9a-fA-F]{6})\s*,\s*(?<dark>#[0-9a-fA-F]{6})\s*\)$");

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

        (string light, _) = Token(Root(), named.Groups["name"].Value);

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

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    // A ground of the accent itself, on the page or on the bar.
    [GeneratedRegex(@"(^|[;\s])background:\s*var\(--accent(-bar)?\)")]
    private static partial Regex Ground();

    // Text drawn in the rule's own color.
    [GeneratedRegex(@"(^|[;\s])color:")]
    private static partial Regex Text();
}
