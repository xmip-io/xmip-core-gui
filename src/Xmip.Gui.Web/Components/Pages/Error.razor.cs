using System.Diagnostics;
using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Web.Components.Pages;

// The Error page's code; the page itself is Error.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class Error
#pragma warning restore CA1515
{
    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    [PersistentState]
    public string? RequestId { get; set; }

    private bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    protected override void OnInitialized()
    {
        RequestId ??= Activity.Current?.Id ?? HttpContext?.TraceIdentifier;
    }
}
