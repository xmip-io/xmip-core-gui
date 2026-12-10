using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The SubscriptionTable component's code; the component itself is SubscriptionTable.razor.
public sealed partial class SubscriptionTable
{
    /// <summary>How many rows are drawn.</summary>
    public const int Shown = 200;

    /// <summary>The Subscriptions, already selected and ordered.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<SubscriptionRecord> Records { get; set; } = [];

    /// <summary>What the view asked for them.</summary>
    [Parameter, EditorRequired]
    public SubscriptionQuery Query { get; set; } = new();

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

    // The columns shown and what each is headed, by SubscriptionQuery's words.
    private static readonly (string Column, string Heading)[] s_columns =
    [
        ("subscription", "subscription"), ("cluster", "cluster"), ("node", "node"),
        ("filter", "filter"), ("destination", "leads to"), ("state", "state"),
        ("picked-up", "picked up"), ("held", "held"), ("since", "since"),
    ];

    // The rows drawn, which the head's selection selects.
    private IEnumerable<SubscriptionRecord> Drawn => Records.Take(Shown);

    private string Link(SubscriptionQuery query) => ScopeLink.Subscriptions(query, Carried);

    private string Sort(string column, string? order) =>
        Link(Query with { Sort = column, Order = order });

    private Task Pick(SubscriptionRecord entry, bool on)
    {
        Picked.Set(entry, on);
        return PickedChanged.InvokeAsync();
    }

    private Task PickAll(bool on)
    {
        Picked.SetAll(Drawn, on);
        return PickedChanged.InvokeAsync();
    }

    private static string ClusterOf(SubscriptionRecord entry) =>
        ScopeTree.Join([SubscriptionQuery.Cluster(entry)]);
}
