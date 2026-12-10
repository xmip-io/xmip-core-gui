using Microsoft.AspNetCore.Components;
using Xmip.Operate;

namespace Xmip.Gui.Components;

// The XmipUri component's code; the component itself is XmipUri.razor.
public sealed partial class XmipUri
{
    /// <summary>What the scheme is, as its tooltip says.</summary>
    public const string SchemeSaid =
        "A Xmip URI: each step after it a link to what lies at and beneath that step.";

    /// <summary>The URI's steps, top first: the runtime's.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<UriStepRecord> Steps { get; set; } = [];

    /// <summary>Where a step's link goes: the view standing at it.</summary>
    [Parameter, EditorRequired]
    public Func<UriStepRecord, string> At { get; set; } = _ => string.Empty;
}
