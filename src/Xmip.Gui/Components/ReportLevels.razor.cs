using System.Globalization;
using Microsoft.AspNetCore.Components;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ReportLevels component's code; the component itself is ReportLevels.razor.
public sealed partial class ReportLevels
{
    /// <summary>The Report's entry: what its parameter is called.</summary>
    [Parameter, EditorRequired]
    public required ReportEntry Entry { get; set; }

    /// <summary>What the runtime opened: read or probed, and found.</summary>
    [Parameter, EditorRequired]
    public required ReportProbed Probed { get; set; }

    /// <summary>The address of one row, by its name, in full.</summary>
    [Parameter, EditorRequired]
    public Func<string, string> Link { get; set; } = _ => string.Empty;

    [Parameter]
    public TreeAddress? Address { get; set; }

    private string Milliseconds =>
        Probed.TookMilliseconds.ToString(CultureInfo.InvariantCulture);

    // A state's tooltip: what its count counts.
    private string Counted(ReportCount count) =>
        $"How many rows, a {Probed.Row} each, are {count.State}";

    // How the Report was opened, as the time it took says on hover.
    private string HowOpened =>
        $"How the runtime opened the {Probed.Report} Report: read is what a node already "
        + "holds, probed is a Quest; either changes nothing";

    // What a row's link opens, as its tooltip says.
    private static string OpeningFull(string row) =>
        $"Open {row} in full: what was found, what is behind it and the actions that close it";
}
