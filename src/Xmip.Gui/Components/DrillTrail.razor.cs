using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The DrillTrail component's code; the component itself is DrillTrail.razor.
public sealed partial class DrillTrail
{
    /// <summary>What the view's top is called, lower case.</summary>
    [Parameter, EditorRequired]
    public string Top { get; set; } = string.Empty;

    /// <summary>Where the drill stands: a cluster, a node, or null for the
    /// top.</summary>
    [Parameter]
    public string? Location { get; set; }

    /// <summary>The view's address standing at a location, null for its
    /// top.</summary>
    [Parameter, EditorRequired]
    public Func<string?, string> At { get; set; } = _ => string.Empty;

    /// <summary>The one opened, as its crumb says it and links to it.</summary>
    [Parameter]
    public (string Label, string Href)? Opened { get; set; }

    /// <summary>The opened one's crumb's tooltip, where its view has one: an
    /// Instance's identifier says what identifies it (ADR-0066, amendment
    /// 2026-12-09).</summary>
    [Parameter]
    public string? OpenedTitle { get; set; }

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    /// <summary>The steps below the top that are no scope, each as its crumb
    /// says it and links to it.</summary>
    [Parameter]
    public IReadOnlyList<(string Label, string Href)> Steps { get; set; } = [];

    /// <summary>The steps of a Xmip URI beneath its cluster down to where the
    /// drill stands — the node, a Port, a Definition — each as its crumb says
    /// it, links to it and its tooltip says what it is; where given, they
    /// stand in place of the location's node (ADR-0066, amendment
    /// 2026-12-09).</summary>
    [Parameter]
    public IReadOnlyList<(string Label, string Href, string Title)>? Beneath { get; set; }

    // Each crumb, and its tooltip where it has one: the cluster's, as every
    // surface names it (ADR-0028, amendment 2026-11-28), and the opened one's.
    private IEnumerable<(string Label, string Href, string? Title)> Trail
    {
        get
        {
            yield return (Top, At(null), null);

            foreach ((string label, string href) in Steps)
            {
                yield return (label, href, null);
            }

            if (Location is not { Length: > 0 } location)
            {
                yield break;
            }

            string[] parts = ScopeTree.Parts(location);
            if (parts.Length > 0)
            {
                ClusterNamed named = ClusterNamed.Of(parts[0], Surfaces.For(parts[0]));
                string cluster = ScopeTree.Join([parts[0]]);
                yield return ($"cluster {named.Shown}", At(cluster), named.Title);
            }

            if (Beneath is { } beneath)
            {
                foreach ((string label, string href, string title) in beneath)
                {
                    yield return (label, href, title);
                }
            }
            else if (ScopeTree.Node(location) is { Length: > 0 } node)
            {
                yield return ($"node {node}", At(location), null);
            }

            if (Opened is { } opened)
            {
                yield return (opened.Label, opened.Href, OpenedTitle);
            }
        }
    }
}
