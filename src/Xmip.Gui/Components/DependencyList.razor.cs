using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

public sealed partial class DependencyList
{
    [Parameter, EditorRequired]
    public required IEnumerable<DependencyResource> Items { get; set; }

    [Parameter, EditorRequired]
    public required Func<string, string> Link { get; set; }

    [Parameter]
    public string? Node { get; set; }

    [CascadingParameter]
    private TreeAddress Address { get; set; } = null!;

    [Parameter]
    public string? Branch { get; set; }

    private static string Observed(DependencyPlacement place) =>
        place.ObservedUnixNanos is long time
            ? DateTimeOffset.FromUnixTimeMilliseconds(time / 1_000_000)
                .ToLocalTime().ToString("G", CultureInfo.CurrentCulture)
            : "—";

    private static string Attempts(DependencyPlacement place) =>
        place.Attempts is null ? "—" : $"{place.Refused} / {place.Attempts}";
}
