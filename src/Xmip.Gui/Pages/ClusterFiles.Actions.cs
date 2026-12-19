using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Pages;

public sealed partial class ClusterFiles
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private string? _handledAction;

    /// <summary>The file action chosen from the Xmip menu.</summary>
    [SupplyParameterFromQuery(Name = "action")]
    public string? Action { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        string key = $"{Cluster}/{Action}";
        if (_handledAction == key)
        {
            return;
        }

        _handledAction = key;
        if (Tools is null)
        {
            // Browsers require a person's gesture for file selection and external apps.
            return;
        }

        switch (Action)
        {
            case "load":
                await Pick();
                break;
            case "open":
                await OpenAssociated();
                break;
            case "open-with":
                await OpenWith();
                break;
            default:
                return;
        }

        Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("action", (string?)null),
            replace: true);
        StateHasChanged();
    }
}
