using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The ActAnswer component's code; the component itself is ActAnswer.razor.
public sealed partial class ActAnswer
{
    /// <summary>What to say; empty before an act, or where nothing was
    /// refused.</summary>
    [Parameter]
    public string Said { get; set; } = string.Empty;

    private string Class =>
        Said.StartsWith("REFUSED", StringComparison.Ordinal) ? "refused"
        : Said.StartsWith("UNCERTAIN", StringComparison.Ordinal) ? "uncertain"
        : string.Empty;
}
