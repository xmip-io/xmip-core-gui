using Microsoft.AspNetCore.Components;
using Xmip.Abi.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ReportKindLabel component's code; the component itself is ReportKindLabel.razor.
public sealed partial class ReportKindLabel
{
    /// <summary>The kind and the runtime's words for it: a legend's, or an
    /// entry's own (<see cref="ReportEntry.Words"/>).</summary>
    [Parameter, EditorRequired]
    public required ReportKindWords Words { get; set; }

    /// <summary>Whether the name is shown beside the icon: the legend's,
    /// and nowhere else.</summary>
    [Parameter]
    public bool Named { get; set; }

    // The glyph for each kind, by the kind's number in the header: the one
    // choice this component makes. A kind with no glyph is shown by its name.
    private (string Name, string Path)? Glyph => Words.Kind switch
    {
        ReportKind.ExistingData => ("page",
            "M3.5 1.5h6l3 3v10h-9z M9.5 1.5v3h3 M5.5 7.5h5 M5.5 10h5 M5.5 12.5h3"),
        ReportKind.Quest => ("probing",
            "M7.5 14.5h-5v-13h6l3 3v3 M8.5 1.5v3h3 M4.5 6.5h4 M4.5 9h2"
                + " M13.5 11a2.5 2.5 0 1 1-5 0a2.5 2.5 0 1 1 5 0 M12.8 12.8l2 2"),
        _ => null,
    };
}
