using Microsoft.AspNetCore.Components;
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

    // Each cluster as every surface shows it, its short name, the tooltip
    // carrying the rest (ADR-0028, amendments 2026-11-28); the link keeps the
    // cluster's name, the one its file declares.
    private ClusterNamed Named(string held) => ClusterNamed.Of(held, Surfaces.For(held));

    private string Title(string held) =>
        Surfaces.Publishing(held)
            ? Named(held).Title
            : $"{Named(held).Title} — nothing published; its roll has ended";
}
