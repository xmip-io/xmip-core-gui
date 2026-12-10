using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ReportTable component's code; the component itself is ReportTable.razor.
public sealed partial class ReportTable
{
    /// <summary>Every Report and the words of each kind, as the runtime
    /// listed them.</summary>
    [Parameter, EditorRequired]
    public required ReportListing Listing { get; set; }

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    // Where an entry opens: nowhere while it is not available; one the
    // runtime opens at its own level here, a quick one another view
    // presents at that view.
    private string? Link(ReportEntry entry) =>
        !entry.Available ? null
        : entry.Opens ? ScopeLink.Reports(Carried, report: entry.Name)
        : ScopeLink.Presented(entry, Carried);
}
