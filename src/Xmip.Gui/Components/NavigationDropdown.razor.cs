using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

/// <summary>A navigation disclosure: Tab reaches its links, Escape closes
/// it and returns focus to its button. Only one panel is opened by the bar.</summary>
public sealed partial class NavigationDropdown
{
    private ElementReference _button;

    /// <summary>The task menu and its shared destinations.</summary>
    [Parameter, EditorRequired]
    public required NavigationMenu Menu { get; set; }

    /// <summary>Whether this menu is open.</summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>Asks the bar to open this menu, or close the open panel.</summary>
    [Parameter]
    public EventCallback<string?> OpenChanged { get; set; }

    /// <summary>The host's administration links, with its own role gates.</summary>
    [Parameter]
    public IReadOnlyList<string> Links { get; set; } = [];

    private string Panel => $"navigation-{Menu.Tab.Word}";

    private Task Toggle() => OpenChanged.InvokeAsync(Open ? null : Menu.Tab.Word);

    private Task Close() => OpenChanged.InvokeAsync(null);

    private async Task Pressed(KeyboardEventArgs key)
    {
        if (Open && key.Key == "Escape")
        {
            await Close();
            await _button.FocusAsync();
        }
    }
}
