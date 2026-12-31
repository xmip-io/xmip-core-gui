using Microsoft.AspNetCore.Components;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The InstanceDetail component's code; the component itself is InstanceDetail.razor.
public sealed partial class InstanceDetail
{
    /// <summary>What a step of the path links to, as its tooltip says.</summary>
    public const string HopSaid =
        "The Definition that took this step, on the node that took it: every Instance of it "
        + "there.";

    /// <summary>The Instance opened.</summary>
    [Parameter, EditorRequired]
    public required WorkProcessInstanceRecord Instance { get; set; }

    /// <summary>Where a step of its URI goes: this Instance for its last
    /// step, the view standing at any other.</summary>
    [Parameter, EditorRequired]
    public Func<UriStepRecord, string> Drilled { get; set; } = _ => string.Empty;

    /// <summary>The view standing at a URI: every Instance at or beneath
    /// it.</summary>
    [Parameter, EditorRequired]
    public Func<string, string> At { get; set; } = _ => string.Empty;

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
        new XmipFailedMessageRecord(
            Instance.Node,
            string.Empty,
            Instance.FailedBy,
            0,
            $"{Instance.Code}: {Instance.Reason}"),
    ];
}
