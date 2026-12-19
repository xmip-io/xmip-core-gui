namespace Xmip.Gui.Pages;

public sealed partial class ClusterFiles
{
    private FileSystemWatcher? _fileWatch;
    private string? _watchedPath;
    private int _closed;

    // Directory events include an editor's atomic temporary-file replacement.
    private void WatchSource(string? path)
    {
        if (OperatingSystem.IsBrowser())
        {
            return;
        }

        if (string.Equals(path, _watchedPath, StringComparison.Ordinal))
        {
            return;
        }

        _fileWatch?.Dispose();
        _fileWatch = null;
        _watchedPath = path;
        if (path is null || Path.GetDirectoryName(path) is not { } directory
            || !Directory.Exists(directory))
        {
            return;
        }

        _fileWatch = new FileSystemWatcher(directory, Path.GetFileName(path))
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
        };
        _fileWatch.Changed += Changed;
        _fileWatch.Created += Changed;
        _fileWatch.Deleted += Changed;
        _fileWatch.Renamed += Changed;
        _fileWatch.EnableRaisingEvents = true;
    }

    private void Changed(object sender, FileSystemEventArgs change)
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        string? path = _watchedPath;
        _ = RefreshAsync(path);
    }

    private async Task RefreshAsync(string? path)
    {
        Task refresh = InvokeAsync(() =>
        {
            if (Volatile.Read(ref _closed) == 0 && path is not null && path == _watchedPath)
            {
                Open(path);
                StateHasChanged();
            }
        });
        await refresh.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing
            | ConfigureAwaitOptions.ContinueOnCapturedContext);
        if (!refresh.IsCompletedSuccessfully && Volatile.Read(ref _closed) == 0)
        {
            await DispatchExceptionAsync(refresh.Exception?.InnerException
                ?? new TaskCanceledException(refresh));
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !OperatingSystem.IsBrowser())
        {
            Interlocked.Exchange(ref _closed, 1);
            _fileWatch?.Dispose();
            _fileWatch = null;
        }

        base.Dispose(disposing);
    }
}
