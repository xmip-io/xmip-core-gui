using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Components;

// The Pick component's code; the component itself is Pick.razor.
public sealed partial class Pick
{
    /// <summary>Whether it is selected.</summary>
    [Parameter]
    public bool Checked { get; set; }

    /// <summary>What selecting it does, said as its tooltip.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>Raised with whether it is selected now.</summary>
    [Parameter]
    public EventCallback<bool> Changed { get; set; }

    private Task Changing(ChangeEventArgs change) =>
        Changed.InvokeAsync(change.Value is true
            || string.Equals(change.Value as string, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(change.Value as string, "on", StringComparison.OrdinalIgnoreCase));
}
