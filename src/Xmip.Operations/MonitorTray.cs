using Xmip.Gui.Surface;

namespace Xmip.Operations;

/// <summary>Monitor health in the system tray, independent of the window's visibility.</summary>
#pragma warning disable CA1515 // The public MAUI application's injected constructor names it.
public sealed partial class MonitorTray : IDisposable
#pragma warning restore CA1515
{
    private Window? _window;
    private MonitorIndicator _reading = new(string.Empty, "no health recorded", "none");

    public async Task AttachAsync(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
#if WINDOWS
        await PrepareAsync(window);
#else
        await Task.CompletedTask;
#endif
        _window = window;
        Paint();
    }

    public void Show(MonitorIndicator reading)
    {
        if (_reading == reading)
        {
            return;
        }

        _reading = reading;
        MainThread.BeginInvokeOnMainThread(Paint);
    }

    private void Paint()
    {
        if (_window is not { } window)
        {
            return;
        }

        window.Title = Caption(_reading);
        PaintTray(_reading);
    }

    private static string Caption(MonitorIndicator reading) => reading.Cluster.Length == 0
        ? "Xmip Operations"
        : $"Xmip Operations — {reading.Cluster}: {reading.Mood}";

    /// <summary>Remove the tray entry and release its native resources on exit.</summary>
    public void Dispose()
    {
        CloseTray();
        _window = null;
        GC.SuppressFinalize(this);
    }

    partial void PaintTray(MonitorIndicator reading);
    partial void CloseTray();
}
