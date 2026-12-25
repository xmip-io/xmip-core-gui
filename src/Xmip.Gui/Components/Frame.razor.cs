using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Hosting;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The Frame component's code; the component itself is Frame.razor.
public sealed partial class Frame : IDisposable
{
    private bool _menu;
    private Themed? _frame;
    private bool _focus;
    private int _count;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    private TopNav? _bar;
    private ClusterMenu? _files;
    private string? _pending;

    private bool CanView()
    {
        RoleContext? context = Services.GetService<RoleContext>();
        if (context is null)
        {
            return false;
        }
        context.Cluster = Surfaces.Showing(Asked());
        return context.MayObserve();
    }

    private void Shortcut(KeyboardEventArgs key)
    {
        if (key.Repeat)
        {
            return;
        }

        string letter = key.Key.ToUpperInvariant();
        bool control = (key.CtrlKey || key.MetaKey) && !key.AltKey;
        bool alternate = key.AltKey && key.ShiftKey && !key.CtrlKey && !key.MetaKey;
        bool native = Services.GetService<ClusterFileTools>() is not null;
        if (alternate && letter == "F")
        {
            FileMenu(null);
        }
        else if (control && native && !key.ShiftKey && letter == "O")
        {
            FileMenu("open");
        }
        else if (control && native && key.ShiftKey && letter == "S" && _count > 0)
        {
            FileMenu("save");
        }
        else if (alternate && letter == "X" && _count > 0)
        {
            string? selected = Asked();
            Surfaces.Close(Surfaces.Showing(selected));
            Show(Surfaces.Showing(null));
        }
        else if (alternate && _count > 0)
        {
            _bar?.Shortcut(key.Code);
        }
        else if (control && !key.ShiftKey && letter == "Z" && Surfaces.CanUndo)
        {
            Show(Surfaces.Undo(Asked()));
        }
        else if (control && (key.ShiftKey ? letter == "Z" : letter == "Y") && Surfaces.CanRedo)
        {
            Show(Surfaces.Redo(Asked()));
        }
    }

    private string? Asked() =>
        HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query)["cluster"];

    private void Show(string name)
    {
        string path = Navigation.ToBaseRelativePath(Navigation.Uri);
        Navigation.NavigateTo(ScopeLink.Cluster(path, name));
    }

    private void FileMenu(string? action)
    {
        _pending = action;
        if (_count == 0)
        {
            _menu = true;
        }
        else
        {
            _bar?.ShowFiles();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_pending is { } action)
        {
            _pending = null;
            ClusterMenu? menu = _count == 0 ? _files : _bar?.Files;
            if (menu is not null)
            {
                await menu.RunAsync(action);
            }
        }

        if (_focus && _frame is not null)
        {
            _focus = false;
            await _frame.FocusAsync();
        }
    }

    [Inject]
    private ClusterSurfaces Surfaces { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _count = Surfaces.Clusters.Count(name => name.Length > 0);
        Surfaces.Changed += Changed;
    }

    private void Changed(object? sender, EventArgs change) =>
        _ = InvokeAsync(() =>
        {
            int count = Surfaces.Clusters.Count(name => name.Length > 0);
            _focus = count != _count;
            _count = count;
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
