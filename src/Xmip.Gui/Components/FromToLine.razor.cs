using Microsoft.AspNetCore.Components;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The FromToLine component's code; the component itself is FromToLine.razor.
public sealed partial class FromToLine
{
    /// <summary>What the runtime said of the row's scope.</summary>
    [Parameter]
    public FromTo? Said { get; set; }
}
