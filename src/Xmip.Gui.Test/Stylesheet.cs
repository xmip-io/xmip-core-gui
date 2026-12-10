using System.Text.RegularExpressions;

namespace Xmip.Gui.Test;

/// <summary>
/// The GUI's one stylesheet read as rules, by what each says rather than by
/// how the sheet is laid out: a rule's selectors, each with its whitespace
/// collapsed, and its declarations, each property with its value. A test asks
/// for a token's value or a rule's presence, never for the sheet's text, so
/// formatting the sheet moves no test.
/// </summary>
internal sealed partial class Stylesheet
{
    private Stylesheet(IReadOnlyList<CssRule> rules)
    {
        Rules = rules;
    }

    /// <summary>The sheet both hosts load, as the build copies it beside the
    /// tests.</summary>
    public static Stylesheet Gui { get; } =
        Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixture", "xmip.css")));

    /// <summary>Every rule in the sheet's order, a media query's each on its
    /// own.</summary>
    public IReadOnlyList<CssRule> Rules { get; }

    /// <summary>The rules written for <paramref name="selector"/>, alone or
    /// among others.</summary>
    public IEnumerable<CssRule> For(string selector)
    {
        return Rules.Where(rule => rule.Selects(selector));
    }

    /// <summary>Whether a rule for <paramref name="selector"/> declares
    /// <paramref name="property"/> as <paramref name="value"/>.</summary>
    public bool Says(string selector, string property, string value)
    {
        return For(selector).Any(rule => rule.Says(property, value));
    }

    /// <summary>The rules of <paramref name="text"/>, its comments counting
    /// for nothing.</summary>
    public static Stylesheet Read(string text)
    {
        string sheet = Comment().Replace(text, " ");
        List<CssRule> rules = [];
        Stack<string> within = [];
        int start = 0;

        for (int at = 0; at < sheet.Length; at++)
        {
            switch (sheet[at])
            {
                case '{':
                    string prelude = Collapsed(sheet[start..at]);

                    if (prelude.StartsWith('@'))
                    {
                        within.Push(prelude);
                        start = at + 1;
                        break;
                    }

                    int close = sheet.IndexOf('}', at);
                    rules.Add(new CssRule(
                        start,
                        within.Count > 0 ? within.Peek() : null,
                        [.. Parts(prelude, ',').Select(Collapsed)],
                        Declarations(sheet[(at + 1)..close])));
                    at = close;
                    start = close + 1;
                    break;
                case '}':
                    within.TryPop(out _);
                    start = at + 1;
                    break;
                case ';':
                    start = at + 1;
                    break;
                default:
                    break;
            }
        }

        return new Stylesheet(rules);
    }

    /// <summary><paramref name="text"/> with every run of whitespace one
    /// space, and none at either end.</summary>
    public static string Collapsed(string text)
    {
        return Whitespace().Replace(text, " ").Trim();
    }

    private static (string Property, string Value)[] Declarations(string body)
    {
        List<(string Property, string Value)> declared = [];

        foreach (string part in Parts(body, ';'))
        {
            int colon = part.IndexOf(':', StringComparison.Ordinal);

            if (colon > 0)
            {
                declared.Add((part[..colon].Trim(), Collapsed(part[(colon + 1)..])));
            }
        }

        return [.. declared];
    }

    // `text` cut at each `separator` outside brackets and quotes, the empty
    // pieces left out.
    private static IEnumerable<string> Parts(string text, char separator)
    {
        int depth = 0;
        char quote = '\0';
        int start = 0;

        for (int at = 0; at <= text.Length; at++)
        {
            char one = at < text.Length ? text[at] : separator;

            if (quote != '\0')
            {
                quote = one == quote ? '\0' : quote;
                continue;
            }

            switch (one)
            {
                case '"' or '\'':
                    quote = one;
                    break;
                case '(' or '[':
                    depth++;
                    break;
                case ')' or ']':
                    depth--;
                    break;
                default:
                    if (one == separator && depth == 0)
                    {
                        string piece = text[start..at].Trim();

                        if (piece.Length > 0)
                        {
                            yield return piece;
                        }

                        start = at + 1;
                    }

                    break;
            }
        }
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
