using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

// The TopNav component's code; the component itself is TopNav.razor.
public sealed partial class TopNav
{
    // The view being dragged, by its word; null where none is.
    private string? _dragged;

    // Whether the ‹ and › stand beside each view: Settings' Arrange turns it.
    private bool _arranging;

    private string? _openMenu;

    private void SetOpen(string? menu)
    {
        _openMenu = menu;
    }

    private void SettingsOpened(bool open)
    {
        SetOpen(open ? "settings" : null);
    }

    /// <summary>What the host adds to Administration: its own
    /// links.</summary>
    [Parameter]
    public IReadOnlyList<string> Links { get; set; } = [];

    private IReadOnlyList<BarTab> Order => Bar.Order;

    // A dragged view dropped on the view at a place: it takes that place.
    private void Dropped(int at)
    {
        if (_dragged is { } word)
        {
            _dragged = null;
            Keep(BarOrder.Moved(Order, word, at));
        }
    }

    // A view moved by the keyboard's ‹ or › to the place given.
    private void Move(BarTab tab, int to)
    {
        Keep(BarOrder.Moved(Order, tab.Word, to));
    }

    // An order that changes nothing is not kept: the Web host's keeping
    // loads the page again.
    private void Keep(IReadOnlyList<BarTab>? order)
    {
        if (BarOrder.Say(order ?? BarOrder.Default) != BarOrder.Say(Order))
        {
            Bar.Keep(order);
            StateHasChanged();
        }
    }
}
