namespace Xmip.Operations.WinUI;

/// <summary>The application on Windows: it starts the host the way every
/// platform does, through <see cref="MauiProgram.CreateMauiApp"/>.</summary>
public sealed partial class App : MauiWinUIApplication
{
    /// <summary>The first code of the desktop's own to run.</summary>
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }
}
