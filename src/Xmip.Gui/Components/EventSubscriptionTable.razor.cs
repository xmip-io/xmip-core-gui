using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The EventSubscriptionTable component's code; the component itself is
// EventSubscriptionTable.razor.
public sealed partial class EventSubscriptionTable
{
    /// <summary>How many rows are drawn.</summary>
    public const int Shown = 200;

    /// <summary>The Event subscriptions, already selected and ordered.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<EventSubscriptionRecord> Records { get; set; } = [];

    /// <summary>What the view asked for them.</summary>
    [Parameter, EditorRequired]
    public EventSubscriptionQuery Query { get; set; } = new();

    /// <summary>The cluster a link carries, as every view's links do.</summary>
    [Parameter]
    public Carry? Carried { get; set; }

    /// <summary>The rows selected for the action bar, which the view
    /// holds.</summary>
    [Parameter, EditorRequired]
    public Selection Picked { get; set; } = new();

    /// <summary>Raised once the rows selected change, for the view to show
    /// the action bar on them.</summary>
    [Parameter]
    public EventCallback PickedChanged { get; set; }

    // The columns shown and what each is headed, by EventSubscriptionQuery's
    // words.
    private static readonly (string Column, string Heading)[] s_columns =
    [
        ("subscriber", "subscriber"), ("cluster", "cluster"), ("node", "node"),
        ("action", "action"), ("state", "state"), ("queued", "queued"),
        ("delivered", "delivered"), ("missed", "missed"), ("since", "since"),
    ];

    // The rows drawn, which the head's selection selects.
    private IEnumerable<EventSubscriptionRecord> Drawn => Records.Take(Shown);

    private string Link(EventSubscriptionQuery query) =>
        ScopeLink.EventSubscriptions(query, Carried);

    private string Sort(string column, string? order) =>
        Link(Query with { Sort = column, Order = order });

    private Task Pick(EventSubscriptionRecord entry, bool on)
    {
        Picked.Set(entry, on);
        return PickedChanged.InvokeAsync();
    }

    private Task PickAll(bool on)
    {
        Picked.SetAll(Drawn, on);
        return PickedChanged.InvokeAsync();
    }

    private static string ClusterOf(EventSubscriptionRecord entry) =>
        ScopeTree.Join([EventSubscriptionQuery.Cluster(entry)]);
}
