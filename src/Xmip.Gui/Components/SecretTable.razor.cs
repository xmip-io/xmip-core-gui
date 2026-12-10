using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The SecretTable component's code; the component itself is SecretTable.razor.
public sealed partial class SecretTable
{
    /// <summary>The secrets, as the node listed them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<SecretRecord> Records { get; set; } = [];
}
