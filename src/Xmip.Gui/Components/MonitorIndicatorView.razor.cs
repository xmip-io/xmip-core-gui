using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;

namespace Xmip.Gui.Components;

/// <summary>Follows Monitor health on every page for a host's native status indicator.</summary>
public sealed partial class MonitorIndicatorView
{
    /// <summary>The host's receiver, independent of visualization preferences.</summary>
    [Parameter, EditorRequired]
    public Action<MonitorIndicator> Changed { get; set; } = default!;

    /// <inheritdoc />
    protected override void Read() => Changed(MonitorIndicator.Read(Surface, ShownCluster.Shown));
}
