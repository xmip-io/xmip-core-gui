using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The Frame component's code; the component itself is Frame.razor.
public sealed partial class Frame : IDisposable
{
    private bool _menu;

    [Inject]
    private ClusterSurfaces Surfaces { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized() => Surfaces.Changed += Changed;

    private void Changed(object? sender, EventArgs change) =>
        _ = InvokeAsync(() =>
        {
            _menu = false;
            StateHasChanged();
        });

    /// <inheritdoc />
    public void Dispose()
    {
        Surfaces.Changed -= Changed;
        GC.SuppressFinalize(this);
    }

    /// <summary>The host's available Administration tools. The shared
    /// navigation catalog owns their names, destinations and order.</summary>
    [Parameter]
    public IReadOnlyList<string> Links { get; set; } = [];

    /// <summary>The view.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
