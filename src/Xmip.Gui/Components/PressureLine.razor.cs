using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The PressureLine component's code; the component itself is PressureLine.razor.
public sealed partial class PressureLine
{
    /// <summary>The pressure at the row's scope, rolled up beneath it.</summary>
    [Parameter]
    public PressureFigures? Pressure { get; set; }
}
