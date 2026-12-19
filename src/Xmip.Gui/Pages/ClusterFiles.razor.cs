using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Hosting;
using Xmip.Gui.Surface;
using Xmip.Surface;
using System.Text;
using System.Runtime.InteropServices;

namespace Xmip.Gui.Pages;

/// <summary>Open a configuration read-only; the person's editor owns its changes.</summary>
public sealed partial class ClusterFiles
{
    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    private ClusterFileTools? Tools => Services.GetService<ClusterFileTools>();
    private string? _selected;
    private string? _filePath;
    private string _name = string.Empty;
    private string _status = string.Empty;
    private ConfigurationViews? _views;
    private string? _download;

    /// <inheritdoc />
    protected override void Read()
    {
        if (_selected == Cluster)
        {
            return;
        }

        _selected = Cluster;
        string path = Surfaces.ConfigurationFile(Asked);
        string loaded = Surfaces.ConfigurationText(Asked);
        if (loaded.Length > 0)
        {
            if (Path.IsPathFullyQualified(path))
            {
                Open(path);
            }
            else
            {
                ReadText(loaded, path, null);
            }

            return;
        }
        if (path.Length == 0)
        {
            WatchSource(null);
            _views = null;
            _filePath = null;
            _download = null;
            _name = string.Empty;
            _status = "No cluster configuration loaded. Use Xmip → Load cluster configuration…";
            return;
        }

        Open(path);
    }

    private void Open(string path)
    {
        try
        {
            WatchSource(path);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Configuration not found: {path}");
            }

            ReadText(File.ReadAllText(path), Path.GetFileName(path), path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _views = null;
            _filePath = null;
            _status = $"FAILED: {exception.Message}";
        }
    }

    private void ReadText(string text, string name, string? path)
    {
        WatchSource(path);
        _views = null;
        _filePath = null;
        if (!ConfigurationViews.TryRead(text, out ConfigurationViews views, out string refusal))
        {
            _status = $"REFUSED: {refusal}";
            return;
        }

        if (!views.IsCluster)
        {
            _status = "REFUSED: choose a cluster configuration, not a node slice or snapshot.";
            return;
        }

        _views = views;
        bool mayDownload = path is null || Tools is not null
            || Services.GetService<RoleContext>()?.MayConfigure() == true;
        _download = mayDownload ? "data:application/octet-stream;base64,"
            + Convert.ToBase64String(Encoding.UTF8.GetBytes(text)) : null;
        _filePath = path;
        _name = name;
        _status = $"OK: opened {name}; {views.Of("node")?.Entries.Count ?? 0} nodes.";
    }

    private Task Pick() => RunTool(async () =>
    {
        if (Tools is { } tools && await tools.Pick() is { } path)
        {
            LoadText(await File.ReadAllTextAsync(path), Path.GetFileName(path), path);
        }
    });

    private async Task Upload(InputFileChangeEventArgs change)
    {
        try
        {
            await using Stream input = change.File.OpenReadStream();
            using StreamReader reader = new(input);
            LoadText(await reader.ReadToEndAsync(), change.File.Name, null);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException)
        {
            _status = $"FAILED: {exception.Message}";
        }
    }

    private void Reload()
    {
        if (_filePath is { } path)
        {
            Open(path);
        }
    }

    private void LoadText(string text, string name, string? path)
    {
        string cluster = Surfaces.LoadConfiguration(text, name, path);
        ReadText(text, name, path);
        _selected = cluster;
        Navigation.NavigateTo(ScopeLink.Cluster("/cluster-files", cluster));
    }

    private Task OpenAssociated() => RunTool(async () =>
    {
        if (_filePath is { } path && Tools is { } tools && !await tools.Open(path))
        {
            _status = "No application opened the file. Try Open with to choose an application.";
        }
    });

    private Task OpenWith() => RunTool(async () =>
    {
        if (_filePath is { } path && Tools?.OpenWith is { } open && !await open(path))
        {
            _status = "No editor was opened. Your configuration is unchanged.";
        }
    });

    private async Task RunTool(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or COMException or ArgumentException)
        {
            _status = $"FAILED: {exception.Message}";
        }
    }
}
