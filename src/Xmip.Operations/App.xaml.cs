using Microsoft.AspNetCore.Components.WebView.Maui;
using Xmip.Abi.Operate;

namespace Xmip.Operations;

#pragma warning disable CA1724 // MAUI's name for the application; Android.App is the platform's.
#pragma warning disable CA1515 // XAML declares the application public; this part follows it.
public sealed partial class App : Application, Xmip.Gui.Components.IReportWindow
#pragma warning restore CA1515
#pragma warning restore CA1724
{
    private readonly ProgramAudit _audit;
    private readonly MonitorTray _status;
    private int _windows;

    public App(ProgramAudit audit, MonitorTray status)
    {
        _audit = audit;
        _status = status;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        OperationsWindow("/");

    void Xmip.Gui.Components.IReportWindow.Open(string address) =>
        OpenWindow(OperationsWindow(address));

    private Window OperationsWindow(string address)
    {
        BlazorWebView view = new() { HostPage = "wwwroot/index.html", StartPath = address };
        view.RootComponents.Add(new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(Components.Routes),
        });

        Window window = new(new ContentPage { Content = view }) { Title = "Xmip Operations" };
        if (++_windows == 1 && OperatingSystem.IsWindows())
        {
            window.Created += async (_, _) => await _status.AttachAsync(window);
        }

        // The tray and program lifetime belong to the desktop, not to a report.
        window.Destroying += (_, _) =>
        {
            if (--_windows > 0)
            {
                return;
            }

            _status.Dispose();
            _audit.Record("stop", AuditPhase.Finished, AuditSeverity.Information);
        };

        return window;
    }
}
