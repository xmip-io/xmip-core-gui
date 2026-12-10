using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The Why component's code; the component itself is Why.razor.
public sealed partial class Why
{
    /// <summary>The worst leaf beneath the scope, or null when it has none.</summary>
    [Parameter]
    public HealthRecord? Leaf { get; set; }

    /// <summary>Whether the leaf is a link to its place in the drill.</summary>
    [Parameter]
    public bool Linked { get; set; }

    /// <summary>The cluster the link carries, where the host holds more than
    /// one; null where it holds one.</summary>
    [Parameter]
    public Carry? Cluster { get; set; }
}
