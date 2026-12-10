using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The Settings component's code; the component itself is Settings.razor.
public sealed partial class Settings
{
    // The panel's id, which the cog names as what it controls while open.
    private const string Panel = "settings";

    // A cog of six teeth about its hub, on the icons' grid of 16.
    private const string Cog =
        "M6.37 3.27L6.66 1.13H9.34L9.63 3.27A5 5 0 0 1 11.28 4.23L13.28 3.41"
        + "L14.62 5.72L12.91 7.05A5 5 0 0 1 12.91 8.95L14.62 10.28L13.28 12.59"
        + "L11.28 11.77A5 5 0 0 1 9.63 12.73L9.34 14.87H6.66L6.37 12.73"
        + "A5 5 0 0 1 4.72 11.77L2.72 12.59L1.38 10.28L3.09 8.95A5 5 0 0 1 3.09 7.05"
        + "L1.38 5.72L2.72 3.41L4.72 4.23A5 5 0 0 1 6.37 3.27Z"
        + "M10 8a2 2 0 1 1-4 0a2 2 0 1 1 4 0";

    // Arrange's tooltip: what it does, and that it closes the panel.
    private const string ArrangeSaid =
        "Arrange the views; drag one onto another, or move it with ‹ and ›. "
        + "Settings closes so the bar is free; choose Arrange again to end it";

    // What Manage is, and what each of the administration's views opens.
    private const string ManageSaid =
        "The administration: the Configuration, the Secrets and what this host adds";

    private const string ConfigurationSaid =
        "The Configuration: the cluster as configured, the classic tree, each scope "
        + "linked to the same scope in the other views";

    private const string SecretsSaid =
        "The Secrets: what each Location presents to the party it connects to, kept "
        + "by its node, set there and never read back";

    private ElementReference _cog;

    private bool _open;

    /// <summary>Whether the bar is being arranged, a ‹ and a › beside each
    /// view: the bar's to hold, this panel's to turn.</summary>
    [Parameter]
    public bool Arranging { get; set; }

    /// <summary>Told the bar's arranging turned.</summary>
    [Parameter]
    public EventCallback<bool> ArrangingChanged { get; set; }

    /// <summary>Puts the bar's views back in the default order.</summary>
    [Parameter]
    public EventCallback Reset { get; set; }

    /// <summary>What the host adds to Manage after the Configuration and the
    /// Secrets: its own links, each with its tooltip.</summary>
    [Parameter]
    public RenderFragment? Links { get; set; }

    // Arranging turned, and the panel closed so nothing stands over the bar
    // being arranged; focus back on the cog, as Escape leaves it.
    private async Task Arrange()
    {
        _open = false;
        await ArrangingChanged.InvokeAsync(!Arranging);
        await _cog.FocusAsync();
    }

    // The choice in force is not kept again: the Web host's keeping loads
    // the page again.
    private void Choose(IChoice choice, string word)
    {
        if (word != Preferences.Word(choice))
        {
            Preferences.Keep(choice, word);
        }
    }

    private async Task Pressed(KeyboardEventArgs key)
    {
        if (_open && key.Key == "Escape")
        {
            _open = false;
            await _cog.FocusAsync();
        }
    }
}
