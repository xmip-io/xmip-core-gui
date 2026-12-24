using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

/// <summary>A navigation disclosure: Tab reaches its links, Escape closes
/// it and returns focus to its button. Only one panel is opened by the bar.</summary>
public sealed partial class NavigationDropdown
{
    private ElementReference _button;

    private string? _openGroup;

    /// <summary>Show the brand mark as the file menu's button.</summary>
    [Parameter]
    public bool Logo { get; set; }

    /// <summary>File actions that need a native control or a browser gesture.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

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

    /// <summary>Whether this disclosure is inside another task menu.</summary>
    [Parameter]
    public bool Nested { get; set; }

    /// <summary>Closes the containing menu after a destination is chosen.</summary>
    [Parameter]
    public EventCallback DestinationChosen { get; set; }

    private string Panel => $"navigation-{Menu.Tab.Word}";

    private Task Toggle() => OpenChanged.InvokeAsync(Open ? null : Menu.Tab.Word);

    private Task Close() => OpenChanged.InvokeAsync(null);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!Open)
        {
            _openGroup = null;
        }
    }

    private void SetGroup(string? group) => _openGroup = group;

    private async Task Chosen()
    {
        await Close();
        await DestinationChosen.InvokeAsync();
    }

    private async Task Pressed(KeyboardEventArgs key)
    {
        if (Open && key.Key == "Escape")
        {
            await Close();
            await _button.FocusAsync();
        }
    }
}
