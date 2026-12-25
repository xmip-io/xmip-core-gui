using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The StatusBar component's code; the component itself is StatusBar.razor.
public sealed partial class StatusBar
{
    // What the publisher says of its run; empty where it says nothing, and a
    // node run from configuration has no run to say.
    private string Said => Surface.Run() is { Said: true } run ? run.Line() : string.Empty;

    private HealthRecord[] Faults { get; set; } = [];

    /// <inheritdoc />
    protected override void Read()
    {
        Faults = Surface.IsAvailable
            ? [.. Surface.Health(ScopeTree.Root).Where(record =>
                record.Scope.Contains("/OperatorFault/", StringComparison.Ordinal))]
            : [];
    }
}
