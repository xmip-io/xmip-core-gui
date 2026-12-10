using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Pages;

// The Audit page's code; the page itself is Audit.razor.
public sealed partial class Audit
{
    /// <summary>How many records a page draws.</summary>
    public const int Shown = 200;

    [SupplyParameterFromQuery(Name = "pattern")] public string? AskedPattern { get; set; }
    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }
    [SupplyParameterFromQuery(Name = "host")] public string? AskedHost { get; set; }
    [SupplyParameterFromQuery(Name = "program")] public string? AskedProgram { get; set; }
    [SupplyParameterFromQuery(Name = "record")] public string? AskedRecord { get; set; }
    [SupplyParameterFromQuery(Name = "severity")] public string? AskedSeverity { get; set; }
    [SupplyParameterFromQuery(Name = "action")] public string? AskedAction { get; set; }
    [SupplyParameterFromQuery(Name = "from")] public string? AskedFrom { get; set; }
    [SupplyParameterFromQuery(Name = "to")] public string? AskedTo { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? AskedSort { get; set; }
    [SupplyParameterFromQuery(Name = "order")] public string? AskedOrder { get; set; }
    [SupplyParameterFromQuery(Name = "offset")] public int AskedOffset { get; set; }
    [SupplyParameterFromQuery(Name = "verify")] public string? AskedVerify { get; set; }

    private AuditQuery Asking { get; set; } = new();

    private AuditRead? Found { get; set; }

    private string Said { get; set; } = string.Empty;

    private bool Refused => Said.StartsWith("REFUSED", StringComparison.Ordinal);

    private static string Count(AuditRead found) =>
        $"{English.Figure((ulong)found.Matched)} of {English.Figure((ulong)found.Read)} record(s)";

    private AuditEntry? Detail =>
        Asking.Record is { Length: > 0 } && Found is { Records.Count: > 0 } found
            ? found.Records[0]
            : null;

    private AuditQuery Unfiltered =>
        Asking with { Pattern = null, Severity = null, Action = null, From = null, To = null };

    private string PatternSaid =>
        Found is { } found && !string.IsNullOrEmpty(Asking.Pattern)
            ? $"{English.Figure((ulong)found.Matched)} record(s) match {Asking.Pattern}"
            : string.Empty;

    protected override void Read()
    {
        // A view asked for a cluster, and for no one in it, stands at that
        // cluster: the scope its publisher publishes at, never a name.
        string? location = AskedLocation;
        if (location is null && AskedHost is null && Asked is not null)
        {
            location = Surface.Root();
        }

        Asking = new AuditQuery
        {
            Pattern = AskedPattern,
            Location = location,
            Host = AskedHost,
            Program = AskedProgram,
            Record = AskedRecord,
            Severity = AskedSeverity,
            Action = AskedAction,
            From = AskedFrom,
            To = AskedTo,
            Sort = AskedSort,
            Order = AskedOrder,
            Offset = Math.Max(AskedOffset, 0),
            Verify = string.Equals(AskedVerify, "yes", StringComparison.Ordinal),
        };

        try
        {
            if (Audited.TryRead(
                Asking with { Limit = Shown }, out AuditRead? found, out string? refusal))
            {
                Found = found;
                Said = found.File.Length == 0 ? English.NoAuditDirectory() : Remote;
            }
            else
            {
                Found = null;
                Said = refusal;
            }
        }
        catch (Exception unread) when (unread is IOException or InvalidOperationException)
        {
            Found = null;
            Said = $"NATIVE — the audit cannot be read here: {unread.Message}";
        }
    }

    // A cluster that runs on another machine keeps its audit there: what this
    // view reads is this machine's, and it says so — read from what the
    // surface says of where its cluster runs, never its kind
    // (IOperatorSurface.Elsewhere; ADR-0052, amendment 2026-12-09).
    private string Remote =>
        Surface.Elsewhere is { Length: > 0 } elsewhere
            ? $"REMOTE — {elsewhere}, whose audit stays there; what is shown is the audit "
              + "of the machine this host runs on."
            : string.Empty;

    // Each crumb, and its tooltip where it has one: the cluster's, as every
    // surface names it (ADR-0028, amendment 2026-11-28). The Reports come
    // first, on the cluster in view, as the Audit is one of them.
    private IEnumerable<(string Label, string Href, string? Title)> Trail
    {
        get
        {
            AuditQuery top = Asking with
            {
                Location = null,
                Host = null,
                Program = null,
                Record = null,
                Offset = 0,
            };
            yield return ("reports", ScopeLink.Reports(Carried), null);
            yield return ("audit", ScopeLink.Audit(top), null);

            if (Asking.Host is { Length: > 0 } host)
            {
                yield return ($"host {host}", Link(top with { Host = host }), null);
            }

            if (Asking.Location is { Length: > 0 } location)
            {
                foreach ((string label, string scope, string? title) in Steps(location))
                {
                    yield return (label, Link(top with { Location = scope }), title);
                }
            }

            if (Asking.Program is { Length: > 0 } program)
            {
                string named = Link(Asking with { Program = program, Record = null });
                yield return (program, named, null);
            }

            if (Detail is { } entry)
            {
                yield return (Time(entry.At), Link(Asking), null);
            }
        }
    }

    // The steps down to a location: its cluster, the node it is on, and the
    // scope itself where it sits deeper — by the one scope rule, so the node
    // marker is never a step of its own.
    private IEnumerable<(string Label, string Scope, string? Title)> Steps(string location)
    {
        string[] parts = ScopeTree.Parts(location);
        if (parts.Length == 0)
        {
            yield break;
        }

        string cluster = ScopeTree.Join([parts[0]]);
        ClusterNamed named = ClusterNamed.Of(parts[0], Surfaces.For(parts[0]));
        yield return ($"cluster {named.Shown}", cluster, named.Title);

        string node = ScopeTree.Node(location);
        string nodeScope = node.Length > 0 ? $"{cluster}/node/{node}" : cluster;
        if (node.Length > 0)
        {
            yield return ($"node {node}", nodeScope, null);
        }

        string whole = ScopeTree.Join(parts);
        if (!string.Equals(whole, nodeScope, StringComparison.Ordinal))
        {
            yield return (ScopeTree.Name(location), whole, null);
        }
    }

    // One step down: a program narrows where the view stands; a host, a
    // cluster, a node or a deeper scope is where it stands next.
    private AuditQuery Into(AuditGroup group)
    {
        AuditQuery here = Asking with { Offset = 0, Record = null };

        return group.Kind switch
        {
            "program" => here with { Program = group.Who },
            "host" => here with { Host = group.Who, Location = null, Program = null },
            _ => here with { Location = group.Who, Host = null, Program = null },
        };
    }

    private string Link(AuditQuery query) => ScopeLink.Audit(query, Carried);

    private void Go(AuditQuery query) => Nav.NavigateTo(Link(query));

    private void Patterned(string pattern) =>
        Go(Asking with { Pattern = pattern.Length == 0 ? null : pattern, Offset = 0 });

    // A scope's group is named by its last segment beside its kind: cluster
    // <cluster>, node <node>.
    private static string Label(AuditGroup group) =>
        group.Kind is not ("program" or "host") && ScopeTree.Parts(group.Who) is [.., var last]
            ? last
            : group.Who;

    private static string Counted(AuditGroup group) =>
        (group.Errors, group.Warnings) switch
        {
            (0, 0) => "no warning, no error",
            (var errors, var warnings) => $"{errors} error(s) · {warnings} warning(s)",
        };

    private static string Worst(AuditGroup group) =>
        group.Errors > 0 ? "severity-Error"
        : group.Warnings > 0 ? "severity-Warning"
        : "severity-Information";

    /// <summary>A written time as a row shows it: the date and the time to
    /// the millisecond, UTC.</summary>
    public static string Time(string at)
    {
        ArgumentNullException.ThrowIfNull(at);

        return at.Length >= 23 ? string.Concat(at.AsSpan(0, 10), " ", at.AsSpan(11, 12)) : at;
    }
}
