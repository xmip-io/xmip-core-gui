using Microsoft.AspNetCore.Components;
using Xmip.Gui.Surface;
using Xmip.Operate;
using Xmip.Surface;

namespace Xmip.Gui.Components;

// The DeadMessageTable component's code; the component itself is DeadMessageTable.razor.
public sealed partial class DeadMessageTable
{
    /// <summary>How many rows are drawn.</summary>
    public const int Shown = 200;

    /// <summary>The entries, already selected and ordered.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<XmipDeadMessageRecord> Records { get; set; } = [];

    /// <summary>What the view asked for them.</summary>
    [Parameter, EditorRequired]
    public XmipDeadMessageQuery Query { get; set; } = new();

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

    /// <summary>Where the work at a scope came from and went
    /// (<c>IOperatorSurface.FromTo</c>); none where the view has no surface
    /// to ask.</summary>
    [Parameter]
    public Func<string, FromTo>? PathOf { get; set; }

    /// <summary>The publication's tree, where the Receive Location an entry
    /// arrived at is found; none where the view has no surface to ask.</summary>
    [Parameter]
    public ScopeIndex? Index { get; set; }

    // The Receive Locations of the index last asked, by node and name.
    private ScopeIndex? _located;
    private Dictionary<(string Node, string Name), string> _locations = [];

    // The rows drawn, which the head's selection selects.
    private IEnumerable<XmipDeadMessageRecord> Drawn => Records.Take(Shown);

    // The Receive Location an entry was taken at, as the node publishes it:
    // the scope of the kind the first stage configures on the entry's node
    // whose name reads as the entry's — beneath a Receive Port or not, its
    // name encoded in the scope (ADR-0027, amendment 2026-12-09). None where
    // the publication has no such Location.
    private string? LocationScope(XmipDeadMessageRecord entry)
    {
        if (Index is null)
        {
            return null;
        }

        if (!ReferenceEquals(_located, Index))
        {
            _locations = Index.Configured(ScopeTree.Stages[0])
                .GroupBy(scope => (ScopeTree.NodeScope(scope), Index.Label(scope)))
                .ToDictionary(group => group.Key, group => group.First());
            _located = Index;
        }

        return _locations.GetValueOrDefault((entry.Node, entry.ReceiveLocation));
    }

    // The columns shown and what each is headed, by XmipDeadMessageQuery's words.
    private static readonly (string Column, string Heading)[] s_columns =
    [
        ("received", "received"), ("message", "message"), ("cluster", "cluster"),
        ("node", "node"), ("receive-location", "Receive Location"), ("declines", "declines"),
    ];

    private string Link(XmipDeadMessageQuery query) => ScopeLink.DeadMessages(query, Carried);

    private string Sort(string column, string? order) =>
        Link(Query with { Sort = column, Order = order });

    private Task Pick(XmipDeadMessageRecord entry, bool on)
    {
        Picked.Set(entry, on);
        return PickedChanged.InvokeAsync();
    }

    private Task PickAll(bool on)
    {
        Picked.SetAll(Drawn, on);
        return PickedChanged.InvokeAsync();
    }

    private static string ClusterOf(XmipDeadMessageRecord entry) =>
        ScopeTree.Join([XmipDeadMessageQuery.Cluster(entry)]);

    private static string Said(KeyValuePair<string, string> decline) =>
        $"{decline.Key}: {decline.Value}";
}
