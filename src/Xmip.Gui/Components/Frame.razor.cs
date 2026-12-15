using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The Frame component's code; the component itself is Frame.razor.
public sealed partial class Frame
{
    /// <summary>The host's available Administration tools. The shared
    /// navigation catalog owns their names, destinations and order.</summary>
    [Parameter]
    public IReadOnlyList<string> Links { get; set; } = [];

    /// <summary>The view.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
