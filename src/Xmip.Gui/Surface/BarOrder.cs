namespace Xmip.Gui.Surface;

/// <summary>A view on the bar: the word an order names it by, where it is,
/// its name, and where the name is long, the short one navigation shows with
/// the name as its tooltip (the owner, 2026-12-05: <i>in the GUI use DMQ
/// for Dead Message Queue … Use tools we have, tooltips</i>). The Dead
/// Message Queue alone is short; the Event subscriptions are named whole
/// since the bar holds fewer views (ADR-0052, amendment 2026-12-08).</summary>
public sealed record BarTab(
    string Word, string Href, string Name, string? ShortName = null,
    string? Said = null, bool HostOnly = false, bool Visualizes = false)
{
    /// <summary>What the bar shows: the short name where there is one.</summary>
    public string Shown => ShortName ?? Name;

    /// <summary>What the destination opens, as its tooltip.</summary>
    public string Title => Said ?? Name;
}

/// <summary>
/// The main bar's order (ADR-0052, amendment 2026-12-14), kept wherever the
/// host keeps preferences. Frequent views are direct links; reports and
/// administration destinations name their containing entry. Unknown words
/// are dropped, each entry counts once, and missing entries follow in the
/// default order. The first entry's destination is where the bare address opens.
/// </summary>
public static class BarOrder
{
    /// <summary>The cookie a browser keeps the order in.</summary>
    public const string Cookie = "xmip-bar";

    /// <summary>The main-bar entries, in their default order.</summary>
    public static IReadOnlyList<BarTab> Default { get; } =
        [.. NavigationMenu.All.Select(menu => menu.Tab)];

    /// <summary>The order <paramref name="said"/> names, its words separated
    /// by commas, by the rule above; the default where it names
    /// nothing.</summary>
    public static IReadOnlyList<BarTab> Read(string? said)
    {
        ReadOnlySpan<char> text = said;
        List<BarTab> order = [];

        foreach (Range part in text.Split(','))
        {
            if (NavigationMenu.Named(text[part].Trim())?.Tab is { } tab && !order.Contains(tab))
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

}
