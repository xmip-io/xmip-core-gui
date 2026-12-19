using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The SecretTable component's code; the component itself is SecretTable.razor.
public sealed partial class SecretTable
{
    /// <summary>The secrets, as the node listed them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<SecretRecord> Records { get; set; } = [];

    /// <summary>Directions resolved from central Party associations, by secret name.</summary>
    [Parameter]
    public IReadOnlyDictionary<string, string> Directions { get; set; } =
        new Dictionary<string, string>(StringComparer.Ordinal);

    [Parameter]
    public string Empty { get; set; } = "No secret is kept here yet.";
}
