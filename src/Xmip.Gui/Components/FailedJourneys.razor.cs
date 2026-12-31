using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The FailedJourneys component's code; the component itself is FailedJourneys.razor.
public sealed partial class FailedJourneys
{
    /// <summary>The Messages that failed, in the order shown.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<XmipFailedMessageRecord> Messages { get; set; } = [];

    /// <summary>The Journeys selected for the action bar, which the view
    /// holds.</summary>
    [Parameter, EditorRequired]
    public Selection Picked { get; set; } = new();

    /// <summary>Raised once the Journeys selected change, for the view to
    /// show the action bar on them.</summary>
    [Parameter]
    public EventCallback PickedChanged { get; set; }

    private Task Pick(XmipFailedMessageRecord failed, bool on)
    {
        Picked.Set(failed, on);
        return PickedChanged.InvokeAsync();
    }
}
