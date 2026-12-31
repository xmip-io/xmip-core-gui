using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;
using InstanceOf = (
    Xmip.Operate.WorkProcessInstances Process, Xmip.Operate.WorkProcessInstanceRecord Instance);

namespace Xmip.Gui.Pages;

// The Instances page's code; the page itself is Instances.razor.
public sealed partial class Instances
{
    [SupplyParameterFromQuery(Name = "location")] public string? AskedLocation { get; set; }
    [SupplyParameterFromQuery(Name = "kind")] public string? AskedKind { get; set; }
    [SupplyParameterFromQuery(Name = "work-process")] public string? AskedWorkProcess { get; set; }
    [SupplyParameterFromQuery(Name = "instance")] public string? AskedInstance { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? AskedSort { get; set; }
    [SupplyParameterFromQuery(Name = "order")] public string? AskedOrder { get; set; }

    /// <summary>What a section's kind does, as its tooltip says.</summary>
    public const string KindSaid = "Only the Instances of this kind.";

    private WorkProcessInstanceQuery Asking { get; set; } = new();

    private WorkProcessInstanceList Listed { get; set; } = WorkProcessInstanceList.Empty;

    private IReadOnlyList<WorkProcessInstances> Shown { get; set; } = [];

    // Every Instance chosen, in the order asked, and that order: the runtime's.
    private IReadOnlyList<WorkProcessInstanceRecord> Ordered { get; set; } = [];

    private (string Column, bool Descending) Sorted { get; set; } = ("started", true);

    // The Instance opened, with its Work Process; null where none is.
    private (WorkProcessInstances Process, WorkProcessInstanceRecord Instance)? Opened { get; set; }

    // The failed Journeys selected for the action bar, of every Work Process
    // shown, held across the view reading again.
    private Selection Picked { get; } = new();

    // Every failed Journey of the Work Processes shown: what a selection is
    // taken from.
    private IEnumerable<XmipFailedMessageRecord> Failed =>
        Shown.SelectMany(process => process.Failed);

    // What the query was refused, read again with the view.
    private string Refusal { get; set; } = string.Empty;

    private string Counted =>
        $"{English.Figure((ulong)Shown.Sum(process => process.Instances.Count))} of "
        + $"{English.Figure((ulong)Listed.Instances.Count())} Instance(s) · each node publishes "
        + "the newest twenty of each Work Process, Receive Location and Send Location it runs";

    protected override void Read()
    {
        // A view asked for a cluster and for no one in it stands at that
        // cluster: the scope its publisher publishes at, never a name.
        string? location = AskedLocation;
        if (location is null && Asked is not null)
        {
            location = Surface.Root();
        }

        Asking = new WorkProcessInstanceQuery
        {
            Location = location,
            Kind = string.IsNullOrEmpty(AskedKind) ? null : AskedKind,
            WorkProcess = string.IsNullOrEmpty(AskedWorkProcess) ? null : AskedWorkProcess,
            Instance = string.IsNullOrEmpty(AskedInstance) ? null : AskedInstance,
            Sort = string.IsNullOrEmpty(AskedSort) ? null : AskedSort,
            Order = string.IsNullOrEmpty(AskedOrder) ? null : AskedOrder,
        };
        Listed = Surface.WorkProcessInstances();

        if (!Asking.TryApply(
                Listed, out IReadOnlyList<WorkProcessInstances>? chosen, out string? refused)
            || !Asking.TryOrdered(Listed, out IReadOnlyList<InstanceOf>? ordered, out refused)
            || !Asking.TrySortedAs(
                Listed, out (string Column, bool Descending) sorted, out refused))
        {
            (Shown, Ordered, Opened) = ([], [], null);
            Refusal = refused;
            return;
        }

        Shown = chosen;
        Ordered = [.. ordered.Select(one => one.Instance)];
        Sorted = sorted;
        Opened = Asking.One(Listed);
        Refusal = string.Empty;
    }

    private string Link(WorkProcessInstanceQuery query) => ScopeLink.Instances(query, Carried);

    // The view sorted by a column, in the order asked.
    private string SortedBy(string column, string? order) =>
        Link(Asking with { Sort = column, Order = order });

    // The view standing at a location — a cluster, a node, any step of a URI
    // — with no Instance opened: every Instance at or beneath it.
    private string At(string? location) =>
        Link(Asking with { Location = location, Instance = null });

    // A step of `one`'s URI: its last opens the Instance, any other stands the
    // view there.
    private string Drilled(WorkProcessInstanceRecord one, UriStepRecord step) =>
        string.Equals(step.Uri, one.Uri, StringComparison.Ordinal)
            ? Link(Asking with { Instance = one.Instance })
            : At(step.Uri);

    // The opened Instance's last step, its crumb; null where none is opened.
    private UriStepRecord? OpenedStep =>
        Opened?.Instance.UriSteps is [.., UriStepRecord last] ? last : null;

    // The steps beneath the cluster of the URI the drill stands in, each a
    // crumb with its tooltip: the opened Instance's above it, or a list's down
    // to the location where the location is a step of one; null where it is
    // none, and the trail names the location's node.
    private List<(string Label, string Href, string Title)>? Beneath()
    {
        if (Opened is { } opened)
        {
            return Crumbs(opened.Instance.UriSteps.SkipLast(1));
        }

        foreach (WorkProcessInstances list in Listed.WorkProcesses)
        {
            int at = list.UriSteps.ToList().FindIndex(step =>
                string.Equals(step.Uri, Asking.Location, StringComparison.Ordinal));
            if (at >= 0)
            {
                return Crumbs(list.UriSteps.Take(at + 1));
            }
        }

        return null;
    }

    private List<(string Label, string Href, string Title)> Crumbs(
        IEnumerable<UriStepRecord> steps) =>
        [.. steps.Skip(1).Select(step => (step.Shown, At(step.Uri), step.Title))];

    private static string Said(WorkProcessInstances process) =>
        $"{English.Figure((ulong)process.Instances.Count)} Instance(s) · "
        + $"{English.Figure(process.FailedCount)} failed in its queue";
}
