using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The Themed component's code; the component itself is Themed.razor.
public sealed partial class Themed
{
    private ElementReference _root;

    /// <summary>Keyboard actions outside text editors.</summary>
    [Parameter]
    public EventCallback<KeyboardEventArgs> Shortcut { get; set; }

    internal ValueTask FocusAsync() => _root.FocusAsync(preventScroll: true);

    /// <summary>What the host draws: the bar and the view.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Each choice the stylesheet paints by, as data-<key>="<word>".
    private Dictionary<string, object> Painted =>
        Choices.All.ToDictionary(
            choice => "data-" + choice.Key, choice => (object)Preferences.Word(choice));

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Preferences.Changed += Redraw;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Preferences.Changed -= Redraw;
    }

    private void Redraw(object? sender, EventArgs e)
    {
        _ = InvokeAsync(StateHasChanged);
    }
}
