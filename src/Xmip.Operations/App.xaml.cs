using Microsoft.AspNetCore.Components.WebView.Maui;
using Xmip.Abi.Operate;

namespace Xmip.Operations;

#pragma warning disable CA1724 // MAUI's name for the application; Android.App is the platform's.
#pragma warning disable CA1515 // XAML declares the application public; this part follows it.
public sealed partial class App : Application
#pragma warning restore CA1515
#pragma warning restore CA1724
{
    private readonly ProgramAudit _audit;
    private readonly MonitorTray _status;

    public App(ProgramAudit audit, MonitorTray status)
    {
        _audit = audit;
        _status = status;
        InitializeComponent();
    }

    /// <summary>The one window: a BlazorWebView over the shared screens. The
    /// template wrote this as a MainPage.xaml; a page holding one control is
    /// three lines, not a file.</summary>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        BlazorWebView view = new() { HostPage = "wwwroot/index.html" };
        view.RootComponents.Add(new RootComponent
        {
            Selector = "#app",
            ComponentType = typeof(Components.Routes),
        });

        Window window = new(new ContentPage { Content = view }) { Title = "Xmip Operations" };
        if (OperatingSystem.IsWindows())
        {
            window.Created += async (_, _) => await _status.AttachAsync(window);
        }

        // The desktop stops when its one window goes (ADR-0062: what a
        // program started and stopped).
        window.Destroying += (_, _) =>
        {
            _status.Dispose();
            _audit.Record("stop", AuditPhase.Finished, AuditSeverity.Information);
        };

        return window;
    }
}
