using Xmip.Surface;

namespace Xmip.Gui.Components;

/// <summary>Open one regulation away from the renderer, with cancellation
/// honored before the native call starts.</summary>
/// <param name="choice">The runtime-listed regulation to open.</param>
/// <param name="cancellationToken">Stops the run before another native call.</param>
/// <returns>The Report or its refusal; both null if stopped before starting.</returns>
public delegate Task<(ReportProbed? Report, string? Refusal)> ReportProbeAsync(
    string choice, CancellationToken cancellationToken);
