using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The Frame component's code; the component itself is Frame.razor.
public sealed partial class Frame
{
    /// <summary>What the host adds to Settings' Manage row, after the
    /// Configuration and the Secrets: its own links.</summary>
    [Parameter]
    public RenderFragment? Links { get; set; }

    /// <summary>The view.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
