using System.Drawing;
using System.Windows.Forms;
using Microsoft.UI.Windowing;
using Xmip.Gui.Surface;

namespace Xmip.Operations;

#pragma warning disable CA1515 // The public MAUI application's injected constructor names it.
public sealed partial class MonitorTray
#pragma warning restore CA1515
{
    private readonly Dictionary<string, Icon> _icons = [with(StringComparer.Ordinal)];
#pragma warning disable CA2213 // Dispose calls the platform's CloseTray, which disposes both.
    private NotifyIcon? _tray;
    private ContextMenuStrip? _menu;
#pragma warning restore CA2213
    private Microsoft.UI.Xaml.Window? _native;
    private bool _exiting;

    private async Task PrepareAsync(Window window)
    {
        _native = window.Handler?.PlatformView as Microsoft.UI.Xaml.Window
            ?? throw new InvalidOperationException("The Operations window is not ready.");
        byte[] mark = await StatusIcon.ReadMarkAsync();
        foreach (StatusLight light in StatusLight.All)
        {
            using MemoryStream data = new(
                StatusIcon.Draw(mark, light.Red, light.Green, light.Blue));
            using Icon loaded = new(data);
            _icons.Add(light.Name, (Icon)loaded.Clone());
        }

        _menu = new ContextMenuStrip();
        _menu.Items.Add("Show Xmip Operations", null, (_, _) => ShowWindow());
        _menu.Items.Add("Hide Xmip Operations", null, (_, _) => _native?.AppWindow.Hide());
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Exit Xmip Operations", null, (_, _) => Exit());
        _tray = new NotifyIcon
        {
            Icon = _icons["yellow"],
            Text = "Xmip Operations: no health recorded",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowWindow();
        _native.AppWindow.Closing += Closing;
    }

    private void Closing(AppWindow sender, AppWindowClosingEventArgs arguments)
    {
        if (!_exiting)
        {
            arguments.Cancel = true;
            sender.Hide();
        }
    }

    private void ShowWindow()
    {
        _native?.AppWindow.Show();
        _native?.Activate();
    }

    private void Exit()
    {
        _exiting = true;
        if (Microsoft.Maui.Controls.Application.Current is { } app)
        {
            foreach (Microsoft.Maui.Controls.Window window in app.Windows.ToArray())
            {
                app.CloseWindow(window);
            }
        }
        else
        {
            _native?.Close();
        }
    }

    partial void PaintTray(MonitorIndicator reading)
    {
        if (_tray is not { } tray)
        {
            return;
        }

        tray.Icon = _icons[StatusLight.Of(reading.Color).Name];
        string title = $"Xmip Operations — {reading.Cluster}: {reading.Mood}";
        tray.Text = title.Length > 127 ? title[..127] : title;
    }

    partial void CloseTray()
    {
        if (_native is { } native)
        {
            native.AppWindow.Closing -= Closing;
        }

        _tray?.Visible = false;
        _tray?.Dispose();
        _tray = null;
        _menu?.Dispose();
        _menu = null;
        foreach (Icon icon in _icons.Values)
        {
            icon.Dispose();
        }

        _icons.Clear();
        _native = null;
    }
}
