using Microsoft.AspNetCore.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The InstanceDetail component's code; the component itself is InstanceDetail.razor.
public sealed partial class InstanceDetail
{
    /// <summary>The Instance opened.</summary>
    [Parameter, EditorRequired]
    public required WorkProcessInstanceRecord Instance { get; set; }

    /// <summary>The surface the view reads and acts through.</summary>
    [Parameter, EditorRequired]
    public required IOperatorSurface Surface { get; set; }

    /// <summary>Raised once an action was taken, for the view to read
    /// again.</summary>
    [Parameter]
    public EventCallback Acted { get; set; }

    private const string FailedByTitle =
        "The Journey whose turn failed this Instance: its Resume and Dismiss are on the "
        + "action bar";

    // The Journey whose turn failed it, as its Work Process's queue lists
    // every failed one: the object the action bar shows its actions on.
    private IReadOnlyList<IActionable> FailedBy =>
    [
        new FailedMessageRecord(
            Instance.Node,
            string.Empty,
            Instance.FailedBy,
            0,
            $"{Instance.Code}: {Instance.Reason}"),
    ];
}
