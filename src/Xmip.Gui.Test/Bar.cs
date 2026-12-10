using Bunit;
using Microsoft.AspNetCore.Components;

namespace Xmip.Gui.Test;

/// <summary>
/// The one action bar as a test reads and uses it (ActionBar.razor; ADR-0052,
/// amendment 2026-12-09): the actions a type's group shows, by name, and an
/// action taken as an operator takes it — chosen, its preview shown, then
/// confirmed.
/// </summary>
internal static class Bar
{
    /// <summary>The names of the actions the group of the type
    /// <paramref name="type"/> shows, in order, grayed ones among
    /// them.</summary>
    public static string[] Actions<TComponent>(IRenderedComponent<TComponent> view, string type)
        where TComponent : IComponent
    {
        return
        [
            .. view.FindAll($".action-bar .action-group[data-type={type}] button.action")
                .Select(button => button.TextContent.Trim()),
        ];
    }

    /// <summary>Choose the action <paramref name="action"/> on the bar, which
    /// shows its preview, and confirm it.</summary>
    public static void Take<TComponent>(IRenderedComponent<TComponent> view, string action)
        where TComponent : IComponent
    {
        view.Find($".action-bar button[data-action={action}]").Click();
        view.Find(".action-preview .action-confirm").Click();
    }
}
