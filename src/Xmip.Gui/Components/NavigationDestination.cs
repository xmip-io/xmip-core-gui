using System.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Xmip.Gui.Components;

/// <summary>A menu destination, distinguished by its path and selected kind.</summary>
public sealed class NavigationDestination : NavLink
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override bool ShouldMatch(string uriAbsolute)
    {
        if (AdditionalAttributes?.TryGetValue("href", out object? value) != true
            || value is not string href)
        {
            return false;
        }

        Uri target = Navigation.ToAbsoluteUri(href);
        Uri current = new(uriAbsolute);
        if (!string.Equals(target.AbsolutePath.TrimEnd('/'), current.AbsolutePath.TrimEnd('/'),
            StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string? wanted = HttpUtility.ParseQueryString(target.Query)["kind"];
        string? shown = HttpUtility.ParseQueryString(current.Query)["kind"];
        return string.Equals(wanted, shown, StringComparison.OrdinalIgnoreCase)
            && string.Equals(HttpUtility.ParseQueryString(target.Query)["action"],
                HttpUtility.ParseQueryString(current.Query)["action"],
                StringComparison.OrdinalIgnoreCase);
    }
}
