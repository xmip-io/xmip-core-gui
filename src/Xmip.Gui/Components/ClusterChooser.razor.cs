using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ClusterChooser component's code; the component itself is ClusterChooser.razor.
public sealed partial class ClusterChooser
{
    /// <summary>Which cluster the view is on, so the chooser marks it.</summary>
    [Parameter]
    public string? Cluster { get; set; }

    // The address the operator is on, without its query: switching cluster
    // keeps the view and starts the drill and the filter over (ScopeLink).
    private string Path => Nav.ToBaseRelativePath(Nav.Uri);

    private bool Showing(string held) =>
        string.Equals(held, Surfaces.Showing(Cluster), StringComparison.Ordinal);

    private string Mark(string held) =>
        (Showing(held) ? "current" : string.Empty)
        + (Surfaces.Publishing(held) ? string.Empty : " ended");

    // Blazor leaves out an attribute whose value is null, so a pick that is
    // not the one in view carries no aria-current at all.
    private string? Here(string held) => Showing(held) ? "page" : null;

    // Keep the short name on the button and the configuration filename in
    // its tooltip. Links carry the cluster's declared identity.
    private ClusterNamed Named(string held) => Surfaces.Named(held);

    private string CloseTitle(string held) =>
        $"Close {Named(held).SelectionTitle}; running nodes are unaffected";

    private void Close(string held)
    {
        string selected = Surfaces.Showing(Cluster);
        Surfaces.Close(held, selected);
        if (held == selected)
        {
            Nav.NavigateTo(ScopeLink.Cluster(Path, Surfaces.Showing(selected)));
        }
    }

    private string Title(string held) =>
        Surfaces.Publishing(held) || Surfaces.ConfigurationOnly(held)
            ? Named(held).SelectionTitle
            : $"{Named(held).SelectionTitle} — nothing published; its roll has ended";
}
