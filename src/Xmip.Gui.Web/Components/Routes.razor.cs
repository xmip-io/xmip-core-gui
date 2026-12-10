using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Web.Components;

// The Routes component's code; the component itself is Routes.razor.
#pragma warning disable CA1515 // Razor declares the component public; this part follows it.
public sealed partial class Routes
#pragma warning restore CA1515
{
    /// <summary>What the bar's cookie held when the page was asked for
    /// (<see cref="BarOrder.Cookie"/>); null where it held nothing.</summary>
    [Parameter]
    public string? BarSaid { get; set; }

    /// <summary>What each choice's cookie held when the page was asked for,
    /// by the cookie's name (<see cref="PreferenceCookie.Held"/>).</summary>
    [Parameter]
    public IReadOnlyDictionary<string, string>? ChoicesSaid { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Preferences.SaidBar = BarSaid;
        Preferences.SaidChoices = ChoicesSaid ?? ReadOnlyDictionary<string, string>.Empty;
    }
}
