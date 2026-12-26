using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Reports page's code; the page itself is Reports.razor.
public sealed partial class Reports
{
    [SupplyParameterFromQuery(Name = "report")] public string? AskedReport { get; set; }
    [SupplyParameterFromQuery(Name = "parameter")] public string? AskedParameter { get; set; }
    [SupplyParameterFromQuery(Name = "node")] public string? AskedNode { get; set; }
    [SupplyParameterFromQuery(Name = "branch")] public string? Branch { get; set; }
    [SupplyParameterFromQuery(Name = "category")] public string? Category { get; set; }
    [SupplyParameterFromQuery(Name = "item")] public string? Item { get; set; }
    [SupplyParameterFromQuery(Name = "row")] public string? AskedRow { get; set; }

    private ReportListing? Listing { get; set; }

    private ReportEntry? Opened { get; set; }

    private ReportProbed? Probed { get; set; }

    private IReadOnlyList<string> Nodes { get; set; } = [];

    private string Said { get; set; } = string.Empty;

    private bool Refused =>
        Said.StartsWith("REFUSED", StringComparison.Ordinal)
        || Said.StartsWith("FAILED", StringComparison.Ordinal);

    // The address last read: a tick of the publication asks the runtime
    // nothing again, and probes nothing again; a move does.
    private string? _readAt;

    // What this host hosts the view with (ReportHosting.Add on the desktop,
    // and on a web host whose gui.toml names a cluster.xmip); the runtime
    // this process loaded and no file where it registered none.
    private ReportHosting Hosting =>
        Services.GetService<ReportHosting>() ?? ReportHosting.Loaded;

    private ClusterSource? Source { get; set; }

    private string? Unavailable => Surfaces.Count == 0
        ? "No cluster configuration is loaded. Use Xmip → Load… to select one."
        : Surfaces.ConfigurationOnly(Cluster) && Source is null
            ? "This uploaded configuration has no file on the Operations host. "
                + "Reports need a host-accessible cluster configuration file."
            : null;

    // The steps below the top: the Report, what it opened and one row.
    private IEnumerable<(string Label, string Href)> Crumbs
    {
        get
        {
            if (AskedReport is not { Length: > 0 } report)
            {
                yield break;
            }

            yield return (report, ScopeLink.Reports(Carried, report));

            if (Probed is { } probed)
            {
                string said = probed.Parameter is { } choice
                    ? $"{choice} on {probed.Node}"
                    : probed.Node;

                yield return (said, ScopeLink.Reports(
                    Carried, report, AskedParameter, AskedNode));

                if (probed.Full is { } one)
                {
                    yield return (one.Name, ScopeLink.Reports(
                        Carried, report, AskedParameter, AskedNode, one.Name));
                }
            }
        }
    }

    protected override void Read()
    {
        string path = Surfaces.ConfigurationFile(Cluster);
        string at = $"{Cluster}\n{path}\n{AskedReport}\n{AskedParameter}\n{AskedNode}\n{AskedRow}";

        if (at == _readAt)
        {
            return;
        }

        _readAt = at;
        _openingStop?.Cancel();
        _openingStop = null;
        Said = string.Empty;
        Opened = null;
        Probed = null;
        Nodes = [];

        Listing = null;
        Source = ClusterSource.Selected(Surfaces, Cluster, Hosting.Probed);

        if (!Hosting.TryReports(out RuntimeReports? reports, out string? unread))
        {
            Said = $"NATIVE — the Reports cannot be read here: {unread}";
            return;
        }

        // The one Report the address names is the runtime's to find, and a
        // name that is none its to refuse, naming those there are.
        if (AskedReport is { Length: > 0 } report)
        {
            if (!ReportCatalog.TryNamed(
                reports, Audited, report, out ReportListing? named, out string? refused))
            {
                Said = refused;
                return;
            }

            Listing = named;
            Opened = named.Entries[0];
        }
        else
        {
            if (!ReportCatalog.TryList(
                reports, Audited, out ReportListing? all, out string? refused))
            {
                Said = refused;
                return;
            }

            Listing = all;
            Opened = null;
        }

        if (Opened is not null && Source is { } source)
        {
            Nodes = NodesOf(source.Path);
        }

        if (Opened is not null && Asking(Opened))
        {
            Open(reports, Opened);
        }
    }

    // Whether the address asks the Report opened: a choice of its parameter
    // or a row is named, or the runtime opens it with no parameter to
    // choose. A Report another view presents, or one not available, asked so
    // is refused by the runtime, in its words.
    private bool Asking(ReportEntry entry) =>
        AskedParameter is not null
        || AskedRow is not null
        || entry is { Opens: true, Parameter: null };

    // The Report opened on the selected cluster's file, on the node
    // the address names, else its own host default, given the publication
    // this view follows, asked here and never on a tick, which the Firewall &
    // Proxy Report counts each crossing's attempts from; the runtime refuses a
    // cluster's file with no node, naming its nodes, and every one is
    // offered. A host that names none opens nothing, and the entry says
    // where a Report is opened.
    private void Open(RuntimeReports reports, ReportEntry entry)
    {
        if (Source is not { } source)
        {
            return;
        }

        ReportProbe probe = Request(entry, source.Path, AskedParameter, AskedRow);
        ProgramAudit audit = Audited;
        _openingStop = new CancellationTokenSource();
        _opening = OpenAsync(_opening, reports, probe, audit, _openingStop);
    }

    private Task<(ReportProbed? Report, string? Refusal)> ProbeChoiceAsync(
        string choice, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult<(ReportProbed?, string?)>((null, null));
        }

        if (!Hosting.TryReports(out RuntimeReports? reports, out string? unread))
        {
            return Task.FromResult<(ReportProbed?, string?)>((null, unread));
        }

        if (Opened is not { } entry || Source is not { } source)
        {
            return Task.FromResult<(ReportProbed?, string?)>(
                (null, "REFUSED: no configured Report is open."));
        }

        // Capture the publication and host services on the renderer's thread.
        // The native Report contract is stateless and callable from any thread.
        ReportProbe probe = Request(entry, source.Path, choice, null);
        ProgramAudit audit = Audited;
        return ProbeAsync(reports, probe, audit, cancellationToken);
    }

    // Section 25 has no asynchronous ABI. Keep its blocking native probe off
    // the renderer; single openings and batches use this same dispatch.
    private static Task<(ReportProbed? Report, string? Refusal)> ProbeAsync(
        RuntimeReports reports, ReportProbe probe, ProgramAudit audit,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => cancellationToken.IsCancellationRequested
            ? (null, null)
            : Probe(reports, probe, audit));
    }

    private ReportProbe Request(ReportEntry entry, string path, string? choice, string? row) =>
        new(entry.Name, path)
        {
            Parameter = choice,
            Row = row,
            Node = AskedNode ?? Source?.Node,
            Publication = Surface.Published(),
        };

    private static (ReportProbed? Report, string? Refusal) Probe(
        RuntimeReports reports, ReportProbe probe, ProgramAudit audit)
    {
        _ = ReportCatalog.TryOpen(
            reports, probe, audit, out ReportProbed? probed, out string? refused);
        return (probed, refused);
    }

    // The nodes the cluster's file declares, as the runtime's views list
    // them; none for a node's own file, or one not there.
    private static IReadOnlyList<string> NodesOf(string path)
    {
        try
        {
            return ClusterConfiguration.Open(path).Nodes;
        }
        catch (Exception unread) when (unread is IOException or InvalidOperationException)
        {
            return [];
        }
    }

    private string AtNode(string node) =>
        ScopeLink.Reports(Carried, AskedReport, AskedParameter, node, AskedRow);
}
