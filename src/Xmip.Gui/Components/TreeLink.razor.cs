using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Xmip.Gui.Components;

public sealed partial class TreeLink
{
    [Parameter, EditorRequired]
    public required string Href { get; set; }

    [Parameter, EditorRequired]
    public required RenderFragment ChildContent { get; set; }

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private IReportWindow? Window => Services.GetService<IReportWindow>();

    // Enter on a focused anchor also generates a click with the modifier keys.
    private void Follow(MouseEventArgs action)
    {
        if ((action.CtrlKey || action.ShiftKey || action.MetaKey) && Window is { } desktop)
        {
            desktop.Open(Href);
            return;
        }

        Navigation.NavigateTo(Href);
    }
}
