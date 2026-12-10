using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The ReportNodes component's code; the component itself is ReportNodes.razor.
public sealed partial class ReportNodes
{
    /// <summary>The nodes the cluster's file declares.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<string> Nodes { get; set; } = [];

    /// <summary>The node probed; null where none was.</summary>
    [Parameter]
    public string? Node { get; set; }

    /// <summary>The address probing on a node.</summary>
    [Parameter, EditorRequired]
    public Func<string, string> At { get; set; } = _ => string.Empty;

    private bool Here(string node) => string.Equals(node, Node, StringComparison.Ordinal);
}
