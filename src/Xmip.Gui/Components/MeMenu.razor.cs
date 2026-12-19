using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The MeMenu component's code; the component itself is MeMenu.razor.
public sealed partial class MeMenu
{
    // The panel's id, which the Me button names as what it controls while open.
    private const string Panel = "me-menu";

    // Arrange's tooltip: what it does, and that it closes the panel.
    private const string ArrangeSaid =
        "Arrange the task menus; drag one onto another, or move it with ‹ and ›. "
        + "Me closes so the bar is free; choose Arrange again to end it";

    private ElementReference _trigger;

    /// <summary>Whether the preference panel is open.</summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>Asks the bar to open or close the preference panel.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    private Task Toggle() => OpenChanged.InvokeAsync(!Open);

    private Task Close() => OpenChanged.InvokeAsync(false);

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

    // Arranging turned, and the panel closed so nothing stands over the bar
    // being arranged; focus back on the Me button, as Escape leaves it.
    private async Task Arrange()
    {
        await Close();
        await ArrangingChanged.InvokeAsync(!Arranging);
        await _trigger.FocusAsync();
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
        if (Open && key.Key == "Escape")
        {
            await Close();
            await _trigger.FocusAsync();
        }
    }
}
