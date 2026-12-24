using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

// The TopNav component's code; the component itself is TopNav.razor.
public sealed partial class TopNav : IDisposable
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    internal ClusterMenu? Files { get; private set; }

    internal void ShowFiles()
    {
        SetOpen("xmip");
        StateHasChanged();
    }

    internal void Shortcut(string code)
    {
        if (code == "KeyP" && CanVisualize)
        {
            ToggleVisualization();
        }
        else if (code is ['D', 'i', 'g', 'i', 't', >= '1' and <= '9'])
        {
            int index = code[^1] - '1';
            if (index < Order.Count)
            {
                Navigation.NavigateTo(Order[index].Href);
            }
        }
    }

    private bool CanVisualize
    {
        get
        {
            string path = new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/');
            if (path.Length == 0)
            {
                path = BarOrder.Start(Bar.Order);
            }

            foreach (NavigationMenu menu in NavigationMenu.All)
            {
                foreach (BarTab entry in menu.Destinations)
                {
                    if (entry.Visualizes && string.Equals(path,
                        Navigation.ToAbsoluteUri(entry.Href).AbsolutePath.TrimEnd('/'),
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized() => Navigation.LocationChanged += Navigated;

    private void Navigated(object? sender, LocationChangedEventArgs change) =>
        _ = InvokeAsync(StateHasChanged);

    /// <inheritdoc />
    public void Dispose()
    {
        Navigation.LocationChanged -= Navigated;
        GC.SuppressFinalize(this);
    }

    // The view being dragged, by its word; null where none is.
    private string? _dragged;

    // Whether the ‹ and › stand beside each view: Settings' Arrange turns it.
    private bool _arranging;

    private string? _openMenu;

    /// <summary>The shared visualization choice, updated across all views.</summary>
    [CascadingParameter]
    public VisualizeIntegration Visualized { get; set; }

    private bool Visualizing => Bar.Chosen(Choices.VisualizeIntegration) == VisualizeIntegration.On;

    private string VisualizationState =>
        $"{Choices.VisualizeIntegration.Name}: {(Visualizing ? "On" : "Off")}";

    private string VisualizationSaid => VisualizationState + ". " + (Visualizing
        ? "Click to turn visual movement Off in all views; health and counts continue updating."
        : "Click to turn visual movement On in all views; system reduced motion still applies.");

    private void ToggleVisualization() => Bar.Keep(Choices.VisualizeIntegration,
        Visualizing ? VisualizeIntegration.Off : VisualizeIntegration.On);

    private void SetOpen(string? menu)
    {
        _openMenu = menu;
    }

    private void MeOpened(bool open)
    {
        SetOpen(open ? "me" : null);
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
