using Xmip.Gui.Surface;

namespace Xmip.Gui.Pages;

// The Start page's code; the page itself is Start.razor.
public sealed partial class Start
{
    /// <inheritdoc />
    protected override void OnInitialized()
    {
        string query = new Uri(Navigation.Uri).Query;

        Navigation.NavigateTo(
            query.Length > 0 ? $"monitor{query}" : BarOrder.Start(Bar.Order).TrimStart('/'),
            replace: true);
    }
}
