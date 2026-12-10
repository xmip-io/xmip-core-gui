namespace Xmip.Gui.Surface;

/// <summary>A view on the bar: the word an order names it by, where it is,
/// its name, and where the name is long, the short one the bar shows with
/// the name as its tooltip (the owner, 2026-12-05: <i>in the GUI use DMQ
/// for Dead Message Queue … Use tools we have, tooltips</i>). The Dead
/// Message Queue alone is short; the Event subscriptions are named whole
/// since the bar holds fewer views (ADR-0052, amendment 2026-12-08).</summary>
public sealed record BarTab(string Word, string Href, string Name, string? ShortName = null)
{
    /// <summary>What the bar shows: the short name where there is one.</summary>
    public string Shown => ShortName ?? Name;
}

/// <summary>
/// The bar's seven views and the one rule for their order (ADR-0052,
/// amendment 2026-11-12; the owner, the same day: "An operator has to be
/// able to rearrange the major tabs"). The default is the owner's order of
/// usage and need (ADR-0052, amendment 2026-12-08; the owner, the same day:
/// <i>It should be in the order of usage and need</i>). The Audit is a
/// Report and opens under the Reports; the Configuration and the Secrets are
/// reached from Settings. An operator moves a view anywhere, and the first
/// view is where the bare address opens. What a store kept is read by the
/// same rule wherever it is kept: a word it does not know is dropped — a
/// view the bar no longer holds among them — a view named twice counts once,
/// and a view it does not name follows in the default order, so a view added
/// later is never lost.
/// </summary>
public static class BarOrder
{
    /// <summary>The cookie a browser keeps the order in.</summary>
    public const string Cookie = "xmip-bar";

    /// <summary>The views in the order of usage and need: the Monitor, the
    /// Dead Message Queue, the Topology, the Instances, the Subscriptions,
    /// the Event subscriptions and the Reports.</summary>
    public static IReadOnlyList<BarTab> Default { get; } =
    [
        new("monitor", "/monitor", "Monitor"),
        new("dead-messages", "/dead-messages", "Dead Message Queue", "DMQ"),
        new("topology", "/topology", "Topology"),
        new("instances", "/instances", "Instances"),
        new("subscriptions", "/subscriptions", "Subscriptions"),
        new("event-subscriptions", "/event-subscriptions", "Event subscriptions"),
        new("reports", "/reports", "Reports"),
    ];

    /// <summary>The order <paramref name="said"/> names, its words separated
    /// by commas, by the rule above; the default where it names
    /// nothing.</summary>
    public static IReadOnlyList<BarTab> Read(string? said)
    {
        ReadOnlySpan<char> text = said;
        List<BarTab> order = [];

        foreach (Range part in text.Split(','))
        {
            if (Named(text[part].Trim()) is { } tab && !order.Contains(tab))
            {
                order.Add(tab);
            }
        }

        order.AddRange(Default.Where(tab => !order.Contains(tab)));

        return order;
    }

    /// <summary>What a store keeps for <paramref name="order"/>: its words,
    /// separated by commas.</summary>
    public static string Say(IEnumerable<BarTab> order)
    {
        return string.Join(',', order.Select(tab => tab.Word));
    }

    /// <summary><paramref name="order"/> with the view
    /// <paramref name="word"/> names moved to <paramref name="to"/>, held
    /// within the bar; unchanged where no view is called so.</summary>
    public static IReadOnlyList<BarTab> Moved(IReadOnlyList<BarTab> order, string word, int to)
    {
        List<BarTab> moved = [.. order];
        int from = moved.FindIndex(tab => tab.Word == word);

        if (from < 0)
        {
            return order;
        }

        BarTab tab = moved[from];
        moved.RemoveAt(from);
        moved.Insert(Math.Clamp(to, 0, moved.Count), tab);

        return moved;
    }

    /// <summary>Where the bare address opens: the first view.</summary>
    public static string Start(IReadOnlyList<BarTab> order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return order.Count > 0 ? order[0].Href : Default[0].Href;
    }

    /// <summary>What the Web host keeps for an order a browser asked for:
    /// null, to delete the cookie, where it is the default.</summary>
    public static string? Kept(string? asked)
    {
        string said = Say(Read(asked));

        return said == Say(Default) ? null : said;
    }

    // The view a word names; null where none is called so, an empty word
    // among them.
    private static BarTab? Named(ReadOnlySpan<char> word)
    {
        foreach (BarTab tab in Default)
        {
            if (word.SequenceEqual(tab.Word))
            {
                return tab;
            }
        }

        return null;
    }
}
