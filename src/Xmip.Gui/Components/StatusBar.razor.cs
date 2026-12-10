namespace Xmip.Gui.Components;

// The StatusBar component's code; the component itself is StatusBar.razor.
public sealed partial class StatusBar
{
    // What the publisher says of its run; empty where it says nothing, and a
    // node run from configuration has no run to say.
    private string Said => Surface.Run() is { Said: true } run ? run.Line() : string.Empty;

    /// <inheritdoc />
    protected override void Read()
    {
        // Every fact is read as the bar is drawn; nothing is kept between.
    }
}
