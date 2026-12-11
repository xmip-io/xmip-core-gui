namespace Xmip.Operations.WinUI;

/// <summary>The application on Windows: it starts the host the way every
/// platform does, through <see cref="MauiProgram.CreateMauiApp"/>.</summary>
#pragma warning disable CA1515 // XAML declares the application public; this part follows it.
public sealed partial class App : MauiWinUIApplication
#pragma warning restore CA1515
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
