using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The ReportDetail component's code; the component itself is ReportDetail.razor.
public sealed partial class ReportDetail
{
    /// <summary>The Report.</summary>
    [Parameter, EditorRequired]
    public required ReportEntry Entry { get; set; }

    /// <summary>Whether this host has a cluster's configuration to open a
    /// Report on.</summary>
    [Parameter]
    public bool Probing { get; set; }

    /// <summary>Why the selected source cannot be opened here.</summary>
    [Parameter]
    public string? Unavailable { get; set; }

    /// <summary>The node the address names, kept by each choice's
    /// link.</summary>
    [Parameter]
    public string? Node { get; set; }

    /// <summary>The selected parameter value, kept in the address.</summary>
    [Parameter]
    public string? Choice { get; set; }

    /// <summary>Open a selected parameter through the host's Report contract.</summary>
    [Parameter]
    public ReportProbeAsync? ProbeAsync { get; set; }

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    /// <summary>Where a Report the runtime opens is opened, said by a host
    /// that has no cluster's configuration to open it on.</summary>
    public static string Where(string report) =>
        $"The {report} Report opens where a cluster's configuration is at hand: on the "
        + "desktop, on a web host whose gui.toml names its ClusterConfiguration, by xmip "
        + "report and by Get-XmipReport. This host names none, so it lists the Report and "
        + "opens nothing.";

}
