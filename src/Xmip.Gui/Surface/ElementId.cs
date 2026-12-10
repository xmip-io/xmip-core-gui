namespace Xmip.Gui.Surface;

/// <summary>
/// Text as an element id carries it: its letters and digits as written and
/// every other character a dash. The one rule for the Configuration tree's
/// anchors (<see cref="ScopeLink.Anchor"/>) and the Topology's lines.
/// </summary>
internal static class ElementId
{
    /// <summary>Write <paramref name="text"/> into the start of
    /// <paramref name="id"/>, which is at least as long, by the rule
    /// above.</summary>
    public static void Write(ReadOnlySpan<char> text, Span<char> id)
    {
        for (int at = 0; at < text.Length; at++)
        {
            id[at] = char.IsLetterOrDigit(text[at]) ? text[at] : '-';
        }
    }
}
