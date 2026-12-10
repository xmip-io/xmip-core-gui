namespace Xmip.Gui.Surface;

/// <summary>
/// Where the operator's own view is kept: the order of the bar's views and
/// each of the operator's choices, the theme, the accent color and Visualize
/// Integration (ADR-0052, amendments 2026-11-12 and 2026-12-08) — a cookie
/// each for the Web host's browser (<see cref="PreferenceCookie"/>), a local
/// TOML file for the Desktop (<see cref="PreferenceFile"/>). Each keeps the
/// words the rules write (<see cref="BarOrder.Say"/>, <see cref="IChoice"/>)
/// and reads them back by the same rules.
/// </summary>
public interface IPreferenceStore
{
    /// <summary>Raised once something kept changed, so what draws it draws
    /// it again.</summary>
    public event EventHandler? Changed;

    /// <summary>The order kept, as the operator arranged it, or the
    /// default.</summary>
    public IReadOnlyList<BarTab> Order { get; }

    /// <summary>Keep <paramref name="order"/>; null goes back to the
    /// default.</summary>
    public void Keep(IReadOnlyList<BarTab>? order);

    /// <summary>The word kept for <paramref name="choice"/>; null where none
    /// is.</summary>
    public string? Said(IChoice choice);

    /// <summary>Keep <paramref name="word"/> for <paramref name="choice"/>;
    /// its default takes what was kept away.</summary>
    public void Keep(IChoice choice, string word);
}

/// <summary>A choice kept, read and kept by its own rule.</summary>
public static class PreferenceChoices
{
    /// <summary>What <paramref name="store"/> holds for
    /// <paramref name="choice"/>, or its default.</summary>
    public static T Chosen<T>(this IPreferenceStore store, Choice<T> choice)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(choice);

        return choice.Read(store.Said(choice));
    }

    /// <summary>The word in force for <paramref name="choice"/> in
    /// <paramref name="store"/>: the one kept, or its default's.</summary>
    public static string Word(this IPreferenceStore store, IChoice choice)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(choice);

        return choice.Word(store.Said(choice));
    }

    /// <summary>Keep <paramref name="value"/> for <paramref name="choice"/>
    /// in <paramref name="store"/>.</summary>
    public static void Keep<T>(this IPreferenceStore store, Choice<T> choice, T value)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(choice);

        store.Keep(choice, choice.Word(value));
    }
}
