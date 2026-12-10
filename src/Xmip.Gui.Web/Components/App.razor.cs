using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Web.Components;

// The App component's code; the component itself is App.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class App
#pragma warning restore CA1515
{
    // The request this page renders for: its nonce is the policy's. The
    // framework cascades it before the first render, which the compiler cannot
    // see, and a private cascading parameter cannot be required: default!
    // stays.
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    // What the request's cookie of that name holds; null where none.
    private string? Cookie(string name)
    {
        return HttpContext.Request.Cookies[name];
    }
}
