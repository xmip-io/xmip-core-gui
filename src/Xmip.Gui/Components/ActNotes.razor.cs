using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The ActNotes component's code; the component itself is ActNotes.razor.
public sealed partial class ActNotes
{
    /// <summary>What the query was refused; empty where it was not.</summary>
    [Parameter]
    public string Refusal { get; set; } = string.Empty;

    /// <summary>What the last act came to; empty before one.</summary>
    [Parameter]
    public string Answer { get; set; } = string.Empty;

    /// <summary>How many are shown, of how many, and how many paused.</summary>
    [Parameter]
    public string Counted { get; set; } = string.Empty;

    /// <summary>Where an act goes (<see cref="Xmip.Gui.Surface.ActSaid.Where"/>).</summary>
    [Parameter]
    public string Where { get; set; } = string.Empty;
}
