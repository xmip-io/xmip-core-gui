namespace Xmip.Gui.Test;

/// <summary>One rule of the sheet: where it begins, the at-rule it stands in
/// (null for none), its selectors and its declarations in the order
/// written.</summary>
internal sealed record CssRule(
    int At,
    string? Within,
    IReadOnlyList<string> Selectors,
    IReadOnlyList<(string Property, string Value)> Declarations)
{
    /// <summary>Every value the rule declares, for what a value names: a
    /// token, a color.</summary>
    public IEnumerable<string> Values => Declarations.Select(declared => declared.Value);

    /// <summary>Whether the rule is written for <paramref name="selector"/>,
    /// alone or among others.</summary>
    public bool Selects(string selector)
    {
        return Selectors.Contains(selector, StringComparer.Ordinal);
    }

    /// <summary>Whether the rule declares <paramref name="property"/>.</summary>
    public bool Declares(string property)
    {
        return Declarations.Any(declared => declared.Property == property);
    }

    /// <summary>Whether the rule declares <paramref name="property"/> as
    /// <paramref name="value"/>.</summary>
    public bool Says(string property, string value)
    {
        return Declarations.Contains((property, value));
    }

    /// <summary>What the rule last declares <paramref name="property"/> as;
    /// null where it does not.</summary>
    public string? Value(string property)
    {
        return Declarations.LastOrDefault(declared => declared.Property == property).Value;
    }
}
