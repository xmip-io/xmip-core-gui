using Microsoft.Extensions.Logging;
using Xmip.Abi.Operate;
using Xmip.Gui.Hosting;
using Xmip.Gui.Surface;

namespace Xmip.Operations;

/// <summary>
/// The host's start, shared by every platform it is built for. What differs —
/// where its document is, what its paths resolve against, the role, the
/// surfaces and what configures a cluster — is each platform's part:
/// <c>MauiProgram.Desktop.cs</c> on Windows, <c>MauiProgram.Phone.cs</c> on
/// Android and iOS, one of them compiled into any build (ADR-0014, amendment
/// 2026-10-14).
/// </summary>
internal static partial class MauiProgram
{
    /// <summary>The System Process (ADR-0053), and the program every audit
    /// record of this host names.</summary>
    public const string Name = "xmip-operations";

    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton<MonitorTray>();
        if (OperatingSystem.IsWindows())
        {
            builder.Services.AddSingleton<Xmip.Gui.Components.IReportWindow>(
                _ => (App)Application.Current!);
        }

        // The one clock the views read, the system's; a test hands its own.
        builder.Services.AddSingleton(TimeProvider.System);

        // The operator's own view — the bar's order and each choice, the
        // theme, the accent color and Visualize Integration — kept in a local
        // TOML file in
        // the app's data folder (ADR-0052, amendments 2026-11-12 and
        // 2026-12-08).
        builder.Services.AddSingleton<IPreferenceStore>(
            new PreferenceFile(Path.Combine(FileSystem.AppDataDirectory, PreferenceFile.Name)));

        // The platform's part reads its document and registers the role and
        // the surfaces every screen reads; it answers where this host audits.
        ProgramAudit audit = Platform(builder);

        // Everything this host does and every failure, audited through the
        // audit capability (ADR-0062): every error the host logs is a record,
        // and so is every exception nothing handled.
        audit.WatchUnhandled();
        // The container makes the audit's logger, so it disposes it with the host.
        builder.Services.AddSingleton<ILoggerProvider>(_ => new AuditLoggerProvider(audit));
        builder.Services.AddSingleton(audit);

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        MauiApp app = builder.Build();
        audit.Record("start", AuditPhase.Begin, AuditSeverity.Information);

        return app;
    }

    /// <summary>The platform's part of the start: its document read into
    /// <paramref name="builder"/>'s configuration, its role and surfaces
    /// registered, and the audit it records through.</summary>
    private static partial ProgramAudit Platform(MauiAppBuilder builder);
}
