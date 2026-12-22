using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

public sealed partial class DependencyUsage
{
    [Parameter, EditorRequired]
    public required IReadOnlyList<string> Consumers { get; set; }

    private string Explanation => Consumers.Count == 0
        ? "No integration references this resource"
        : $"Used by {string.Join(", ", Consumers)}";
}
