using Microsoft.AspNetCore.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The DeadMessageDetail component's code; the component itself is DeadMessageDetail.razor.
public sealed partial class DeadMessageDetail
{
    /// <summary>The Message opened.</summary>
    [Parameter, EditorRequired]
    public required XmipDeadMessageRecord Message { get; set; }

    /// <summary>The surface the view reads and acts through.</summary>
    [Parameter, EditorRequired]
    public required IOperatorSurface Surface { get; set; }

    /// <summary>Raised once an action was taken, for the view to read
    /// again.</summary>
    [Parameter]
    public EventCallback Acted { get; set; }

    // The Message opened, the one object of the action bar.
    private IReadOnlyList<IActionable> Opened => [Message];

    private (string Heading, string Kind, IReadOnlyList<KeyValuePair<string, string>> Pairs)[]
        Sections =>
    [
        ("gate verdicts", "validation", Message.Validation),
        ("promoted properties", "promoted", Message.Promoted),
        ("declines", "declines", Message.Declines),
    ];
}
