using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Surface;

/// <summary>
/// The Web host's store of the operator's view: the browser's cookies, the
/// bar's order (<see cref="BarOrder.Cookie"/>) and one for each choice
/// (<see cref="IChoice.Cookie"/>). The host reads them as a page is asked
/// for and hands them to the circuit (<see cref="SaidBar"/>,
/// <see cref="SaidChoices"/>), so the page is drawn in them from the first
/// paint. A circuit cannot write a cookie, so keeping asks the host's own
/// address for it (<see cref="Address"/>), which writes the cookie and comes
/// back here: a page load, as rare as arranging the bar or choosing a theme.
/// No script of Xmip's own is involved: JavaScript lives in the VS Code
/// extension alone.
/// </summary>
public sealed class PreferenceCookie(NavigationManager navigation) : IPreferenceStore
{
    /// <summary>The host's address that keeps what a browser chose.</summary>
    public const string Address = "preferences";

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <summary>What the bar's cookie held when the page was asked for;
    /// null where it held nothing.</summary>
    public string? SaidBar { get; set; }

    /// <summary>What each choice's cookie held when the page was asked for,
    /// by the cookie's name; a choice whose cookie held nothing is not
    /// named.</summary>
    public IReadOnlyDictionary<string, string> SaidChoices { get; set; } =
        new Dictionary<string, string>();

    /// <inheritdoc />
    public IReadOnlyList<BarTab> Order => BarOrder.Read(SaidBar);

    /// <summary>What a browser's cookies hold for every choice, by the
    /// cookie's name: what a page asked for hands to its circuit.</summary>
    public static Dictionary<string, string> Held(Func<string, string?> cookie)
    {
        ArgumentNullException.ThrowIfNull(cookie);

        Dictionary<string, string> held = [with(StringComparer.Ordinal)];

        foreach (IChoice choice in Choices.All)
        {
            if (cookie(choice.Cookie) is string said)
            {
                held.Add(choice.Cookie, said);
            }
        }

        return held;
    }

    /// <summary>Where the host sends a browser back to once it kept a
    /// choice: <paramref name="back"/> where it is a path on this host, the
    /// bare address otherwise, never another host's address.</summary>
    public static string Back(string? back)
    {
        return back is { Length: > 0 }
            && back[0] == '/'
            && !back.StartsWith("//", StringComparison.Ordinal)
            && !back.StartsWith("/\\", StringComparison.Ordinal)
            && !back.Contains("://", StringComparison.Ordinal)
            ? back
            : "/";
    }

    /// <inheritdoc />
    public string? Said(IChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        return SaidChoices.TryGetValue(choice.Cookie, out string? said) ? said : null;
    }

    /// <inheritdoc />
    public void Keep(IReadOnlyList<BarTab>? order)
    {
        Ask("bar", order is null ? string.Empty : BarOrder.Say(order));
    }

    /// <inheritdoc />
    public void Keep(IChoice choice, string word)
    {
        ArgumentNullException.ThrowIfNull(choice);

        Ask(choice.Key, choice.Word(word));
    }

    // The host's address asked to keep one choice, and to come back here.
    private void Ask(string what, string said)
    {
        string back = "/" + navigation.ToBaseRelativePath(navigation.Uri);

        Changed?.Invoke(this, EventArgs.Empty);
        navigation.NavigateTo(
            $"{Address}?{what}={Uri.EscapeDataString(said)}&back={Uri.EscapeDataString(back)}",
            forceLoad: true);
    }
}
